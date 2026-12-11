using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Access;
using Termorai.AiServices;
using Termorai.AiServices.Models;
using Termorai.Constants;
using Termorai.Entities.Conversations;
using Termorai.Enums;
using Termorai.LiveUpdates;
using Termorai.Models.Conversations;
using Termorai.Repositories.Conversations;
using Termorai.Search;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus.Local;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace Termorai.Processors;

/// <summary>
/// Produces one queued assistant answer: retrieves passages from the documents the asking user may read right now,
/// asks the local model to answer from those passages only and stores the answer with the passages it cited. When
/// nothing relevant is found the model is not asked at all and the answer says the evidence is insufficient.
/// </summary>
public class AssistantAnswerProcessor : ITransientDependency
{
    private const string NoEvidenceModel = "none";
    private const string NoEvidencePromptVersion = "retrieval-only";

    private readonly IConversationRepository _conversationRepository;
    private readonly IConversationMessageRepository _messageRepository;
    private readonly CollectionAccessResolver _collectionAccessResolver;
    private readonly HybridSearchService _hybridSearchService;
    private readonly IAssistantProvider _assistantProvider;
    private readonly AiUsageRecorder _aiUsageRecorder;
    private readonly LocalModelGate _localModelGate;
    private readonly IDataFilter _dataFilter;
    private readonly ICurrentTenant _currentTenant;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly IGuidGenerator _guidGenerator;
    private readonly IClock _clock;
    private readonly ILocalEventBus _localEventBus;

    public ILogger<AssistantAnswerProcessor> Logger { get; set; } = NullLogger<AssistantAnswerProcessor>.Instance;

    public AssistantAnswerProcessor(
        IConversationRepository conversationRepository,
        IConversationMessageRepository messageRepository,
        CollectionAccessResolver collectionAccessResolver,
        HybridSearchService hybridSearchService,
        IAssistantProvider assistantProvider,
        AiUsageRecorder aiUsageRecorder,
        LocalModelGate localModelGate,
        IDataFilter dataFilter,
        ICurrentTenant currentTenant,
        IUnitOfWorkManager unitOfWorkManager,
        IGuidGenerator guidGenerator,
        IClock clock,
        ILocalEventBus localEventBus
    )
    {
        _conversationRepository = conversationRepository;
        _messageRepository = messageRepository;
        _collectionAccessResolver = collectionAccessResolver;
        _hybridSearchService = hybridSearchService;
        _assistantProvider = assistantProvider;
        _aiUsageRecorder = aiUsageRecorder;
        _localModelGate = localModelGate;
        _dataFilter = dataFilter;
        _currentTenant = currentTenant;
        _unitOfWorkManager = unitOfWorkManager;
        _guidGenerator = guidGenerator;
        _clock = clock;
        _localEventBus = localEventBus;
    }

    /// <returns><c>false</c> when no answer was due.</returns>
    public async Task<bool> ProcessNextAsync(CancellationToken cancellationToken = default)
    {
        ConversationMessage? answer;
        using (_dataFilter.Disable<IMultiTenant>())
        {
            answer = await ClaimNextAsync(cancellationToken);
        }

        if (answer is null)
        {
            return false;
        }

        using (_currentTenant.Change(answer.TenantId))
        {
            var outcome = await AnswerAsync(answer, cancellationToken);
            await StoreAsync(answer.Id, outcome, cancellationToken);
        }

        return true;
    }

    private async Task<ConversationMessage?> ClaimNextAsync(CancellationToken cancellationToken)
    {
        using var unitOfWork = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
        var now = _clock.Now;
        var staleBefore = now.AddMinutes(-ConversationConstants.StaleProcessingMinutes);
        var ids = await _messageRepository.GetDueIdsAcrossTenantsAsync(now, staleBefore, 1, cancellationToken);
        if (ids.Count == 0)
        {
            return null;
        }

        var answer = await _messageRepository.GetAsync(ids[0], cancellationToken: cancellationToken);
        answer.Start(now, staleBefore);
        await _messageRepository.UpdateAsync(answer, autoSave: true, cancellationToken);
        await unitOfWork.CompleteAsync(cancellationToken);
        return answer;
    }

    private async Task<AnswerOutcome> AnswerAsync(ConversationMessage answer, CancellationToken cancellationToken)
    {
        try
        {
            using var unitOfWork = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: false);
            var conversation = await _conversationRepository.GetAsync(answer.ConversationId, cancellationToken: cancellationToken);
            var messages = await _messageRepository.GetListByConversationAsync(conversation.Id, cancellationToken);
            var question = messages.First(m => m.Id == answer.QuestionId).Content;

            // The scope of the asking user as it is now; access removed since the question was asked is respected.
            var scope = await _collectionAccessResolver.GetScopeAsync(conversation.UserId, cancellationToken);
            // A workspace thread searches every collection in the scope; the others are narrowed to theirs.
            var versions = conversation.Scope switch
            {
                ConversationScope.Document => await _hybridSearchService.GetSearchableVersionsAsync(scope, null, conversation.DocumentId, cancellationToken),
                ConversationScope.Collection => await _hybridSearchService.GetSearchableVersionsAsync(scope, conversation.CollectionId, null, cancellationToken),
                _ => await _hybridSearchService.GetSearchableVersionsAsync(scope, null, null, cancellationToken)
            };
            // A question that names contracts by title is answered from those alone: similar clauses of other
            // contracts would otherwise outrank or mix with them.
            var named = DocumentMention.Mentioned(question, versions, v => v.Title);
            var searched = named.Count > 0 ? named : versions;
            var search = await _hybridSearchService.SearchAsync(
                question, SearchMode.Hybrid, searched, ConversationConstants.MaxSources, conversation.TenantId, cancellationToken);
            await unitOfWork.CompleteAsync(cancellationToken);

            if (search.Chunks.Count == 0)
            {
                return AnswerOutcome.NoEvidence();
            }

            var sources = search.Chunks
                .Select((ranked, index) => new CitationSource(
                    $"S{index + 1}", ranked.Chunk.Id, ranked.Version.DocumentId, ranked.Version.DocumentVersionId,
                    ranked.Chunk.PageNumber, ranked.Chunk.SectionHeading, ranked.Chunk.Text))
                .ToList();
            var titles = search.Chunks.ToDictionary(r => r.Chunk.Id, r => r.Version.Title);
            var request = new AssistantAnswerRequest(
                question,
                search.Chunks[0].Version.Language,
                History(messages, answer, versions.Select(v => v.DocumentId).ToHashSet()),
                sources.Select(s => new AssistantSource(s.Label, titles[s.ChunkId], s.PageNumber, s.SectionHeading, s.Text)).ToList());

            await using var slot = await _localModelGate.EnterAsync(LocalModelPriority.Interactive, cancellationToken);
            var stopwatch = AiUsageRecorder.Start();
            var result = await _assistantProvider.AnswerAsync(request, answer.Id.ToString(), cancellationToken);
            await _aiUsageRecorder.RecordAsync(answer.TenantId, AiOperation.AssistantAnswer, result.Model, result.Failure?.Code, stopwatch,
                sources.Count, answer.Id, cancellationToken);
            return result.Succeeded ? new AnswerOutcome(result, sources, null) : new AnswerOutcome(null, sources, result.Failure);
        }
        catch (BusinessException exception)
        {
            // Typically: the user is no longer a member. Nothing is retrieved for them.
            return new AnswerOutcome(null, [], new AiServiceFailure(exception.Code ?? ExceptionCodes.Conversation.InvalidState, IsTransient: false));
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            Logger.LogWarning(exception, "Assistant answer {MessageId} could not be produced.", answer.Id);
            return new AnswerOutcome(null, [], LocalAiResponseClassifier.Unavailable);
        }
    }

    private async Task StoreAsync(Guid answerId, AnswerOutcome outcome, CancellationToken cancellationToken)
    {
        using var unitOfWork = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
        var now = _clock.Now;
        var answer = await _messageRepository.GetAsync(answerId, includeDetails: true, cancellationToken);
        if (answer.Status != AnswerStatus.Processing)
        {
            return;
        }

        if (outcome.IsNoEvidence)
        {
            answer.CompleteWithoutEvidence(NoEvidenceModel, NoEvidencePromptVersion, now);
        }
        else if (outcome.Result is { } result)
        {
            answer.Complete(result.Answer!, result.InsufficientEvidence, result.CitedLabels!, outcome.Sources, result.Model!, result.PromptVersion!,
                _guidGenerator.Create, now);
        }
        else if (outcome.Failure!.IsTransient)
        {
            answer.RetryOrFail(outcome.Failure.Code, now);
        }
        else
        {
            answer.Fail(outcome.Failure.Code, now);
        }

        await _messageRepository.UpdateAsync(answer, autoSave: true, cancellationToken);
        if (answer.IsFinished)
        {
            await _localEventBus.PublishAsync(new WorkFinishedEto(
                answer.UserId, answer.TenantId, LiveEventKind.AssistantAnswer, answer.ConversationId, null,
                answer.Status == AnswerStatus.Completed, answer.FailureCode));
        }

        await unitOfWork.CompleteAsync(cancellationToken);
    }

    /// <summary>The last completed turns before this answer, oldest first.</summary>
    /// <param name="readableDocumentIds">The documents searchable for the user now; answers citing others are left out.</param>
    private static List<AssistantTurn> History(
        IReadOnlyList<ConversationMessage> messages,
        ConversationMessage current,
        IReadOnlySet<Guid> readableDocumentIds
    )
    {
        var questions = messages.Where(m => m.Role == MessageRole.User).ToDictionary(m => m.Id);
        return messages
            .Where(m => m.Role == MessageRole.Assistant && m.Id != current.Id && m.Status == AnswerStatus.Completed
                        && !m.InsufficientEvidence && m.QuestionId is not null && questions.ContainsKey(m.QuestionId.Value)
                        && m.CitesOnly(readableDocumentIds))
            .TakeLast(ConversationConstants.HistoryTurns)
            .Select(m => new AssistantTurn(questions[m.QuestionId!.Value].Content, m.Content))
            .ToList();
    }

    private sealed record AnswerOutcome(AssistantAnswerResult? Result, IReadOnlyList<CitationSource> Sources, AiServiceFailure? Failure)
    {
        public bool IsNoEvidence => Result is null && Failure is null;

        public static AnswerOutcome NoEvidence() => new(null, [], null);
    }
}
