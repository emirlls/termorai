using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Termorai.Constants;
using Termorai.Enums;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Termorai.Entities.Processing;

/// <summary>
/// The ingestion pipeline of one document version, processed one stage at a time by the background worker. Each
/// stage replaces its own output (chunks, vectors, fields, findings) inside one transaction, so retrying a stage never
/// duplicates records. Text extraction and embedding are required; a version whose field extraction or risk
/// evaluation fails for good is still searchable and ends with warnings. An index-only run (a general document, not a
/// contract) ends after embedding.
/// </summary>
public class DocumentProcessingRun : CreationAuditedAggregateRoot<Guid>, IMultiTenant
{
    private readonly List<ProcessingStageAttempt> _attempts = [];

    public Guid? TenantId { get; private set; }
    public Guid DocumentId { get; private set; }
    public Guid DocumentVersionId { get; private set; }

    /// <summary>Carried into every log line and AI service call of the run.</summary>
    public Guid CorrelationId { get; private set; }

    public string PipelineVersion { get; private set; } = default!;
    public ProcessingStage Stage { get; private set; }

    /// <summary>Stops after embedding: the version is searchable, but no contract fields or risk findings are produced.</summary>
    public bool IndexOnly { get; private set; }

    public ProcessingRunStatus Status { get; private set; }
    public int AttemptCount { get; private set; }
    public DateTime NextAttemptAt { get; private set; }
    public DateTime? StartedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }

    /// <summary>Safe error code of the last failure; never a message or a stack trace.</summary>
    public string? FailureCode { get; private set; }

    public string? ParserVersion { get; private set; }
    public string? EmbeddingModel { get; private set; }
    public string? EmbeddingInputVersion { get; private set; }
    public string? ExtractionModel { get; private set; }
    public string? ExtractionPromptVersion { get; private set; }
    public string? ExtractionSchemaVersion { get; private set; }
    public string WarningsJson { get; private set; } = "[]";
    public IReadOnlyCollection<ProcessingStageAttempt> Attempts => _attempts.AsReadOnly();

    protected DocumentProcessingRun()
    {
    }

    public DocumentProcessingRun(
        Guid id,
        Guid tenantId,
        Guid documentId,
        Guid documentVersionId,
        Guid correlationId,
        DateTime now,
        bool indexOnly = false
    ) : base(id)
    {
        IndexOnly = indexOnly;
        TenantId = Check.NotDefaultOrNull<Guid>(tenantId, nameof(tenantId));
        DocumentId = Check.NotDefaultOrNull<Guid>(documentId, nameof(documentId));
        DocumentVersionId = Check.NotDefaultOrNull<Guid>(documentVersionId, nameof(documentVersionId));
        CorrelationId = correlationId;
        PipelineVersion = ProcessingConstants.PipelineVersion;
        Stage = ProcessingStage.TextExtraction;
        Status = ProcessingRunStatus.Pending;
        NextAttemptAt = now;
    }

    /// <summary>The key of the current stage's output; the same for every attempt of the stage.</summary>
    public string IdempotencyKey => $"{DocumentVersionId:N}:{Stage}:{PipelineVersion}";

    public IReadOnlyList<string> Warnings => JsonSerializer.Deserialize<string[]>(WarningsJson) ?? [];

    public bool IsFinished => Status is ProcessingRunStatus.Completed or ProcessingRunStatus.CompletedWithWarnings or ProcessingRunStatus.Failed;

    public bool CanStart(DateTime now, DateTime staleBefore)
    {
        var isDue = Status == ProcessingRunStatus.Pending && NextAttemptAt <= now;
        var isStale = Status == ProcessingRunStatus.Processing && StartedAt <= staleBefore;
        return isDue || isStale;
    }

    public void Start(DateTime now, DateTime staleBefore, Guid attemptId)
    {
        if (!CanStart(now, staleBefore))
        {
            throw new BusinessException(ExceptionCodes.Processing.InvalidState);
        }

        // A stale attempt (worker crashed) is closed before the next one opens.
        _attempts.FirstOrDefault(a => a.IsOpen)?.Finish(false, ExceptionCodes.LocalAiService.Timeout, now);

        AttemptCount++;
        Status = ProcessingRunStatus.Processing;
        StartedAt = now;
        FailureCode = null;
        _attempts.Add(new ProcessingStageAttempt(attemptId, TenantId, Id, Stage, AttemptCount, IdempotencyKey, now));
    }

    public void RecordParser(string parserVersion)
    {
        ParserVersion = Check.NotNullOrWhiteSpace(parserVersion, nameof(parserVersion), ProcessingConstants.VersionLabelMaxLength);
    }

    public void RecordEmbeddingModel(string model, string inputVersion)
    {
        EmbeddingModel = Check.NotNullOrWhiteSpace(model, nameof(model), ProcessingConstants.ModelNameMaxLength);
        EmbeddingInputVersion = Check.NotNullOrWhiteSpace(inputVersion, nameof(inputVersion), ProcessingConstants.VersionLabelMaxLength);
    }

    public void RecordExtractionModel(string model, string promptVersion, string schemaVersion)
    {
        ExtractionModel = Check.NotNullOrWhiteSpace(model, nameof(model), ProcessingConstants.ModelNameMaxLength);
        ExtractionPromptVersion = Check.NotNullOrWhiteSpace(promptVersion, nameof(promptVersion), ProcessingConstants.VersionLabelMaxLength);
        ExtractionSchemaVersion = Check.NotNullOrWhiteSpace(schemaVersion, nameof(schemaVersion), ProcessingConstants.VersionLabelMaxLength);
    }

    public void AddWarning(string warning)
    {
        var warnings = Warnings.ToList();
        if (warnings.Contains(warning))
        {
            return;
        }

        warnings.Add(warning);
        SetWarnings(warnings);
    }

    /// <summary>Closes the current stage successfully and queues the next one right away.</summary>
    public void CompleteStage(DateTime now)
    {
        EnsureProcessing();
        CloseAttempt(true, null, now);
        Advance(now);
    }

    /// <summary>Schedules another attempt with exponential backoff, or gives the stage up once the attempts are used.</summary>
    public void RetryOrFail(string failureCode, DateTime now)
    {
        EnsureProcessing();
        if (AttemptCount >= ProcessingConstants.MaxAttemptCount)
        {
            Fail(failureCode, now);
            return;
        }

        FailureCode = SafeCode(failureCode);
        CloseAttempt(false, FailureCode, now);
        NextAttemptAt = now.AddMinutes(Math.Pow(2, AttemptCount - 1));
        StartedAt = null;
        Status = ProcessingRunStatus.Pending;
    }

    /// <summary>
    /// Gives the current stage up. A required stage fails the run; an analysis stage leaves a warning and the run
    /// moves on, because the version is already searchable.
    /// </summary>
    public void Fail(string failureCode, DateTime now)
    {
        EnsureProcessing();
        FailureCode = SafeCode(failureCode);
        CloseAttempt(false, FailureCode, now);

        var warning = Stage switch
        {
            ProcessingStage.FieldExtraction => ProcessingConstants.Warnings.FieldExtractionFailed,
            ProcessingStage.RiskEvaluation => ProcessingConstants.Warnings.RiskEvaluationFailed,
            _ => null
        };

        if (warning is null)
        {
            Status = ProcessingRunStatus.Failed;
            StartedAt = null;
            CompletedAt = now;
            return;
        }

        AddWarning(warning);
        Advance(now);
    }

    /// <summary>
    /// Queues a failed run again from the stage that failed, or a run with warnings from its first failed analysis
    /// stage. Earlier stages are not repeated, and each stage replaces its own output.
    /// </summary>
    public void Retry(DateTime now)
    {
        var restartStage = Status switch
        {
            ProcessingRunStatus.Failed => Stage,
            ProcessingRunStatus.CompletedWithWarnings when Warnings.Contains(ProcessingConstants.Warnings.FieldExtractionFailed)
                                                             || Warnings.Contains(ProcessingConstants.Warnings.ObligationSuggestionsFailed)
                => ProcessingStage.FieldExtraction,
            ProcessingRunStatus.CompletedWithWarnings when Warnings.Contains(ProcessingConstants.Warnings.RiskEvaluationFailed)
                => ProcessingStage.RiskEvaluation,
            _ => throw new BusinessException(ExceptionCodes.Processing.InvalidState)
        };

        SetWarnings(Warnings.Where(w => w is not ProcessingConstants.Warnings.FieldExtractionFailed
            and not ProcessingConstants.Warnings.RiskEvaluationFailed
            and not ProcessingConstants.Warnings.ObligationSuggestionsFailed));
        Stage = restartStage;
        Status = ProcessingRunStatus.Pending;
        AttemptCount = 0;
        FailureCode = null;
        StartedAt = null;
        CompletedAt = null;
        NextAttemptAt = now;
    }

    /// <summary>What the document shows while this run belongs to its current version.</summary>
    public DocumentStatus ToDocumentStatus()
    {
        return Status switch
        {
            ProcessingRunStatus.Completed => DocumentStatus.Ready,
            ProcessingRunStatus.CompletedWithWarnings => DocumentStatus.PartiallyReady,
            ProcessingRunStatus.Failed => DocumentStatus.Failed,
            _ when Stage == ProcessingStage.TextExtraction && Status == ProcessingRunStatus.Pending && _attempts.Count == 0
                => DocumentStatus.Queued,
            _ => Stage switch
            {
                ProcessingStage.TextExtraction => DocumentStatus.Extracting,
                ProcessingStage.Embedding => DocumentStatus.Indexing,
                _ => DocumentStatus.Analyzing
            }
        };
    }

    private void Advance(DateTime now)
    {
        Stage = IndexOnly && Stage == ProcessingStage.Embedding ? ProcessingStage.Completed : Stage + 1;
        AttemptCount = 0;
        StartedAt = null;
        NextAttemptAt = now;
        if (Stage != ProcessingStage.Completed)
        {
            Status = ProcessingRunStatus.Pending;
            return;
        }

        CompletedAt = now;
        Status = Warnings.Count == 0 ? ProcessingRunStatus.Completed : ProcessingRunStatus.CompletedWithWarnings;
    }

    private void CloseAttempt(bool succeeded, string? failureCode, DateTime now)
    {
        _attempts.LastOrDefault(a => a.IsOpen)?.Finish(succeeded, failureCode, now);
    }

    private void SetWarnings(IEnumerable<string> warnings)
    {
        var json = JsonSerializer.Serialize(warnings.ToArray());
        WarningsJson = json.Length <= ProcessingConstants.WarningsJsonMaxLength ? json : WarningsJson;
    }

    private void EnsureProcessing()
    {
        if (Status != ProcessingRunStatus.Processing)
        {
            throw new BusinessException(ExceptionCodes.Processing.InvalidState);
        }
    }

    private static string SafeCode(string failureCode)
    {
        var code = Check.NotNullOrWhiteSpace(failureCode, nameof(failureCode));
        return code.Length <= ProcessingConstants.FailureCodeMaxLength ? code : code[..ProcessingConstants.FailureCodeMaxLength];
    }
}
