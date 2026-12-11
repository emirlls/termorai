using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Termorai.AiServices;
using Termorai.AiServices.Models;
using Termorai.Constants;
using Termorai.Entities.Documents;
using Termorai.Entities.Processing;
using Termorai.Enums;
using Termorai.Extensions;
using Termorai.Extraction;
using Termorai.LiveUpdates;
using Termorai.Managers.Documents;
using Termorai.Managers.Extraction;
using Termorai.Managers.Obligations;
using Termorai.Managers.Risks;
using Termorai.Models.Risks;
using Termorai.Repositories.Documents;
using Termorai.Repositories.Extraction;
using Termorai.Repositories.Processing;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Local;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace Termorai.Processors;

/// <summary>
/// Runs one stage of one queued processing run: claims it, does the slow work (AI service calls) outside any
/// transaction and stores the stage output with the run's new state in one transaction. Every stage replaces its own
/// output, so a retried stage never duplicates records. Transient AI failures are retried with backoff.
/// </summary>
public class DocumentProcessingProcessor : ITransientDependency
{
    private readonly IDocumentProcessingRunRepository _runRepository;
    private readonly IContractDocumentRepository _documentRepository;
    private readonly IDocumentVersionRepository _versionRepository;
    private readonly IDocumentChunkRepository _chunkRepository;
    private readonly IExtractedFieldRepository _extractedFieldRepository;
    private readonly ContractDocumentManager _contractDocumentManager;
    private readonly ExtractionManager _extractionManager;
    private readonly RiskManager _riskManager;
    private readonly ObligationSynchronizer _obligationSynchronizer;
    private readonly ObligationProposalManager _obligationProposalManager;
    private readonly IDocumentTextExtractor _documentTextExtractor;
    private readonly IEmbeddingProvider _embeddingProvider;
    private readonly IContractExtractionProvider _contractExtractionProvider;
    private readonly AiUsageRecorder _aiUsageRecorder;
    private readonly LocalModelGate _localModelGate;
    private readonly IDataFilter _dataFilter;
    private readonly ICurrentTenant _currentTenant;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly IClock _clock;
    private readonly ILocalEventBus _localEventBus;

    public ILogger<DocumentProcessingProcessor> Logger { get; set; } = NullLogger<DocumentProcessingProcessor>.Instance;

    public DocumentProcessingProcessor(
        IDocumentProcessingRunRepository runRepository,
        IContractDocumentRepository documentRepository,
        IDocumentVersionRepository versionRepository,
        IDocumentChunkRepository chunkRepository,
        IExtractedFieldRepository extractedFieldRepository,
        ContractDocumentManager contractDocumentManager,
        ExtractionManager extractionManager,
        RiskManager riskManager,
        ObligationSynchronizer obligationSynchronizer,
        ObligationProposalManager obligationProposalManager,
        IDocumentTextExtractor documentTextExtractor,
        IEmbeddingProvider embeddingProvider,
        IContractExtractionProvider contractExtractionProvider,
        AiUsageRecorder aiUsageRecorder,
        LocalModelGate localModelGate,
        IDataFilter dataFilter,
        ICurrentTenant currentTenant,
        IUnitOfWorkManager unitOfWorkManager,
        IClock clock,
        ILocalEventBus localEventBus
    )
    {
        _runRepository = runRepository;
        _documentRepository = documentRepository;
        _versionRepository = versionRepository;
        _chunkRepository = chunkRepository;
        _extractedFieldRepository = extractedFieldRepository;
        _contractDocumentManager = contractDocumentManager;
        _extractionManager = extractionManager;
        _riskManager = riskManager;
        _obligationSynchronizer = obligationSynchronizer;
        _obligationProposalManager = obligationProposalManager;
        _documentTextExtractor = documentTextExtractor;
        _embeddingProvider = embeddingProvider;
        _contractExtractionProvider = contractExtractionProvider;
        _aiUsageRecorder = aiUsageRecorder;
        _localModelGate = localModelGate;
        _dataFilter = dataFilter;
        _currentTenant = currentTenant;
        _unitOfWorkManager = unitOfWorkManager;
        _clock = clock;
        _localEventBus = localEventBus;
    }

    /// <returns><c>false</c> when no run was due.</returns>
    public async Task<bool> ProcessNextAsync(CancellationToken cancellationToken = default)
    {
        DocumentProcessingRun? run;
        using (_dataFilter.Disable<IMultiTenant>())
        {
            run = await ClaimNextAsync(cancellationToken);
        }

        if (run is null)
        {
            return false;
        }

        // Everything after the claim runs inside the run's workspace, with tenant filtering back on.
        using (_currentTenant.Change(run.TenantId))
        {
            Logger.LogInformation(
                "Processing run {RunId} stage {Stage} attempt {Attempt} (correlation {CorrelationId}).",
                run.Id, run.Stage, run.AttemptCount, run.CorrelationId);

            var outcome = await RunStageAsync(run, cancellationToken);
            await StoreOutcomeAsync(run.Id, run.Stage, outcome, cancellationToken);
        }

        return true;
    }

    private async Task<DocumentProcessingRun?> ClaimNextAsync(CancellationToken cancellationToken)
    {
        using var unitOfWork = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
        var now = _clock.Now;
        var staleBefore = now.AddMinutes(-ProcessingConstants.StaleProcessingMinutes);
        var ids = await _runRepository.GetDueIdsAcrossTenantsAsync(now, staleBefore, 1, cancellationToken);
        if (ids.Count == 0)
        {
            return null;
        }

        var run = await _runRepository.GetAsync(ids[0], includeDetails: true, cancellationToken);
        run.Start(now, staleBefore, Guid.NewGuid());
        await _runRepository.UpdateAsync(run, autoSave: true, cancellationToken);
        await unitOfWork.CompleteAsync(cancellationToken);
        return run;
    }

    private async Task<ProcessingStageOutcome> RunStageAsync(DocumentProcessingRun run, CancellationToken cancellationToken)
    {
        try
        {
            return run.Stage switch
            {
                ProcessingStage.TextExtraction => await ExtractTextAsync(run, cancellationToken),
                ProcessingStage.Embedding => await EmbedAsync(run, cancellationToken),
                ProcessingStage.FieldExtraction => await ExtractFieldsAsync(run, cancellationToken),
                // Rules are deterministic and fast: they run inside the result transaction.
                _ => new ProcessingStageOutcome(null)
            };
        }
        catch (BusinessException exception)
        {
            return ProcessingStageOutcome.Failed(new AiServiceFailure(exception.Code ?? ExceptionCodes.Processing.InvalidResult, IsTransient: false));
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            Logger.LogWarning(exception, "Processing run {RunId} stage {Stage} failed (correlation {CorrelationId}).", run.Id, run.Stage, run.CorrelationId);
            return ProcessingStageOutcome.Failed(LocalAiResponseClassifier.Unavailable);
        }
    }

    private async Task<ProcessingStageOutcome> ExtractTextAsync(DocumentProcessingRun run, CancellationToken cancellationToken)
    {
        var version = await ReadAsync(() => _versionRepository.GetAsync(run.DocumentVersionId, cancellationToken: cancellationToken), cancellationToken);
        var file = await _contractDocumentManager.GetFileAsync(version, cancellationToken);
        var stopwatch = AiUsageRecorder.Start();
        DocumentTextExtractionResult result;
        await using (file.Content)
        {
            result = await _documentTextExtractor.ExtractAsync(file.FileName, file.ContentType, file.Content, run.CorrelationId.ToString(), cancellationToken);
        }

        await _aiUsageRecorder.RecordAsync(run.TenantId, AiOperation.TextExtraction, result.ParserVersion, result.Failure?.Code, stopwatch,
            result.Chunks?.Count ?? 0, run.CorrelationId, cancellationToken);
        return result.Succeeded ? new ProcessingStageOutcome(null, Text: result) : ProcessingStageOutcome.Failed(result.Failure!);
    }

    private async Task<ProcessingStageOutcome> EmbedAsync(DocumentProcessingRun run, CancellationToken cancellationToken)
    {
        var chunks = await ReadAsync(() => _chunkRepository.GetListByVersionAsync(run.DocumentVersionId, cancellationToken), cancellationToken);
        var model = await _embeddingProvider.GetModelAsync(cancellationToken);
        if (!model.Succeeded)
        {
            return ProcessingStageOutcome.Failed(model.Failure!);
        }

        var vectors = new Dictionary<Guid, float[]>();
        foreach (var batch in chunks.Chunk(ProcessingConstants.EmbeddingBatchSize))
        {
            var stopwatch = AiUsageRecorder.Start();
            var inputs = batch.Select(chunk => EmbeddingInput(chunk)).ToList();
            var result = await _embeddingProvider.EmbedAsync(new EmbeddingRequest(EmbeddingConstants.DocumentInputType, inputs), cancellationToken);
            await _aiUsageRecorder.RecordAsync(run.TenantId, AiOperation.Embedding, result.ModelName, result.Failure?.Code, stopwatch,
                inputs.Count, run.CorrelationId, cancellationToken);
            if (!result.Succeeded)
            {
                return ProcessingStageOutcome.Failed(result.Failure!);
            }

            // Every batch must come from the model announced up front; a model swap mid-run is retried as a whole.
            if (result.ModelName != model.ModelName || result.InputVersion != model.InputVersion)
            {
                return ProcessingStageOutcome.Failed(new AiServiceFailure(ExceptionCodes.Processing.EmbeddingModelMismatch, IsTransient: true));
            }

            for (var i = 0; i < batch.Length; i++)
            {
                vectors[batch[i].Id] = result.Vectors![i];
            }
        }

        return new ProcessingStageOutcome(null, Embeddings: new EmbeddingBatch(model.ModelName!, model.InputVersion!, vectors));
    }

    private async Task<ProcessingStageOutcome> ExtractFieldsAsync(DocumentProcessingRun run, CancellationToken cancellationToken)
    {
        var (version, chunks) = await ReadAsync(async () => (
            await _versionRepository.GetAsync(run.DocumentVersionId, cancellationToken: cancellationToken),
            await _chunkRepository.GetListByVersionAsync(run.DocumentVersionId, cancellationToken)), cancellationToken);

        var passages = new List<PassageItem>();
        var characters = 0;
        foreach (var chunk in chunks)
        {
            if (characters + chunk.Text.Length > ExtractionConstants.MaxPromptCharacters)
            {
                break;
            }

            characters += chunk.Text.Length;
            passages.Add(new PassageItem(chunk.ChunkIndex, chunk.PageNumber, chunk.SectionHeading, chunk.Text));
        }

        var request = new ContractExtractionRequest(
            ContractFieldCatalog.SchemaVersion,
            version.Language,
            ContractFieldCatalog.Fields.Select(f => new FieldSchemaItem(f.Key, f.ValueType.ToString(), f.Description)).ToList(),
            passages);

        // The chat model runs one request at a time; interactive questions go before this background work.
        await using var slot = await _localModelGate.EnterAsync(LocalModelPriority.Background, cancellationToken);
        var stopwatch = AiUsageRecorder.Start();
        var result = await _contractExtractionProvider.ExtractAsync(request, run.CorrelationId.ToString(), cancellationToken);
        await _aiUsageRecorder.RecordAsync(run.TenantId, AiOperation.FieldExtraction, result.Result?.Model, result.Failure?.Code, stopwatch,
            passages.Count, run.CorrelationId, cancellationToken);
        if (!result.Succeeded)
        {
            return ProcessingStageOutcome.Failed(result.Failure!);
        }

        var truncated = result.Result!.Truncated || passages.Count < chunks.Count;
        return new ProcessingStageOutcome(null, Extraction: result.Result with { Truncated = truncated });
    }

    private async Task StoreOutcomeAsync(Guid runId, ProcessingStage stage, ProcessingStageOutcome outcome, CancellationToken cancellationToken)
    {
        using var unitOfWork = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
        var now = _clock.Now;
        var run = await _runRepository.GetAsync(runId, includeDetails: true, cancellationToken);
        var version = await _versionRepository.GetAsync(run.DocumentVersionId, cancellationToken: cancellationToken);
        var document = await _documentRepository.GetAsync(run.DocumentId, cancellationToken: cancellationToken);

        if (run.Status != ProcessingRunStatus.Processing || run.Stage != stage)
        {
            // Another worker recovered the run as stale in the meantime; its result wins.
            return;
        }

        var failure = outcome.Failure ?? await ApplyStageAsync(run, version, outcome, cancellationToken);
        var suggestions = failure is null && stage == ProcessingStage.FieldExtraction ? outcome.SuggestionsWaiting : 0;
        if (failure is null)
        {
            run.CompleteStage(now);
        }
        else if (failure.IsTransient)
        {
            run.RetryOrFail(failure.Code, now);
        }
        else
        {
            run.Fail(failure.Code, now);
        }

        await _runRepository.UpdateAsync(run, cancellationToken: cancellationToken);
        document.SyncStatus(version.Id, run.ToDocumentStatus(), version.Language);
        await _documentRepository.UpdateAsync(document, autoSave: true, cancellationToken);

        if (suggestions > 0)
        {
            await _localEventBus.PublishAsync(new WorkFinishedEto(
                version.UploadedByUserId, run.TenantId, LiveEventKind.ObligationSuggestions, document.Id, document.Title,
                Succeeded: true, FailureCode: null));
        }

        if (run.IsFinished)
        {
            await _localEventBus.PublishAsync(new WorkFinishedEto(
                version.UploadedByUserId, run.TenantId, LiveEventKind.DocumentProcessing, document.Id, document.Title,
                run.Status != ProcessingRunStatus.Failed, run.FailureCode));
        }

        await unitOfWork.CompleteAsync(cancellationToken);
    }

    /// <returns>A failure when the output cannot be stored (e.g. no extractable text); <c>null</c> otherwise.</returns>
    private async Task<AiServiceFailure?> ApplyStageAsync(
        DocumentProcessingRun run,
        DocumentVersion version,
        ProcessingStageOutcome outcome,
        CancellationToken cancellationToken
    )
    {
        switch (run.Stage)
        {
            case ProcessingStage.TextExtraction:
                return await ApplyTextAsync(run, version, outcome.Text!, cancellationToken);

            case ProcessingStage.Embedding:
                var chunks = await _chunkRepository.GetListByVersionAsync(version.Id, cancellationToken);
                if (chunks.Any(chunk => !outcome.Embeddings!.Vectors.ContainsKey(chunk.Id)))
                {
                    // The chunks changed while embedding (text extraction was retried): embed again.
                    return new AiServiceFailure(ExceptionCodes.Processing.InvalidResult, IsTransient: true);
                }

                foreach (var chunk in chunks)
                {
                    chunk.SetEmbedding(outcome.Embeddings!.Model, outcome.Embeddings.InputVersion, outcome.Embeddings.Vectors[chunk.Id]);
                }

                await _chunkRepository.UpdateManyAsync(chunks, cancellationToken: cancellationToken);
                run.RecordEmbeddingModel(outcome.Embeddings!.Model, outcome.Embeddings.InputVersion);
                return null;

            case ProcessingStage.FieldExtraction:
                var extraction = outcome.Extraction!;
                var versionChunks = await _chunkRepository.GetListByVersionAsync(version.Id, cancellationToken);
                await _extractionManager.ApplyAsync(version, versionChunks, extraction, cancellationToken);
                if (extraction.ObligationsFailed)
                {
                    run.AddWarning(ProcessingConstants.Warnings.ObligationSuggestionsFailed);
                }
                else
                {
                    outcome.SuggestionsWaiting = await _obligationProposalManager.ReplaceAsync(
                        version, versionChunks, extraction.Obligations ?? [], extraction.Model, extraction.PromptVersion, cancellationToken);
                }

                run.RecordExtractionModel(extraction.Model, extraction.PromptVersion, extraction.SchemaVersion);
                if (extraction.Truncated)
                {
                    run.AddWarning(ProcessingConstants.Warnings.TextTruncated);
                }

                return null;

            case ProcessingStage.RiskEvaluation:
                await _riskManager.EvaluateAsync(version, await BuildRiskInputAsync(version, cancellationToken), cancellationToken);
                await _obligationSynchronizer.SyncAsync(version, cancellationToken);
                return null;

            default:
                return new AiServiceFailure(ExceptionCodes.Processing.InvalidState, IsTransient: false);
        }
    }

    private async Task<AiServiceFailure?> ApplyTextAsync(
        DocumentProcessingRun run,
        DocumentVersion version,
        DocumentTextExtractionResult text,
        CancellationToken cancellationToken
    )
    {
        run.RecordParser(text.ParserVersion!);
        foreach (var warning in text.Warnings!.Take(5))
        {
            run.AddWarning(warning.Length <= ProcessingConstants.FailureCodeMaxLength ? warning : warning[..ProcessingConstants.FailureCodeMaxLength]);
        }

        if (text.Chunks!.Count == 0)
        {
            return new AiServiceFailure(ExceptionCodes.Processing.NoExtractableText, IsTransient: false);
        }

        var pagesJson = JsonSerializer.Serialize(text.Pages, JsonSerializerOptionsProvider.Web);
        var pagesBlobName = await _contractDocumentManager.SavePagesAsync(version, pagesJson, cancellationToken);
        version.SetExtractedText(pagesBlobName, text.Pages!.Count(p => p.PageNumber is not null), text.Language);
        await _versionRepository.UpdateAsync(version, cancellationToken: cancellationToken);

        await _chunkRepository.DeleteByVersionAsync(version.Id, cancellationToken);
        var chunks = text.Chunks.Select(c => new DocumentChunk(
            Guid.NewGuid(), version.TenantId!.Value, version.DocumentId, version.Id, version.CollectionId, c.Index, c.Text, c.PageNumber,
            c.SectionHeading, c.ParagraphStart, c.ParagraphEnd, c.StartOffset, c.EndOffset, text.Language, c.ContentHash, c.TokenCount));
        await _chunkRepository.InsertManyAsync(chunks, cancellationToken: cancellationToken);
        return null;
    }

    /// <summary>Effective field values (human decisions first) and the version text for the deterministic rules.</summary>
    private async Task<RiskEvaluationInput> BuildRiskInputAsync(DocumentVersion version, CancellationToken cancellationToken)
    {
        var fields = await _extractedFieldRepository.GetListByVersionAsync(version.Id, cancellationToken);
        var chunks = await _chunkRepository.GetListByVersionAsync(version.Id, cancellationToken);
        return new RiskEvaluationInput(
            fields.ToDictionary(f => f.FieldKey, f => f.EffectiveValue),
            chunks.Select(c => new RiskTextPassage(c.Id, c.PageNumber, c.Text)).ToList());
    }

    private static string EmbeddingInput(DocumentChunk chunk)
    {
        var text = string.IsNullOrWhiteSpace(chunk.SectionHeading) ? chunk.Text : $"{chunk.SectionHeading}\n{chunk.Text}";
        return text.Length <= EmbeddingConstants.MaxInputCharacters ? text : text[..EmbeddingConstants.MaxInputCharacters];
    }

    private async Task<T> ReadAsync<T>(Func<Task<T>> read, CancellationToken cancellationToken)
    {
        using var unitOfWork = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: false);
        var value = await read();
        await unitOfWork.CompleteAsync(cancellationToken);
        return value;
    }
}
