using System;
using System.Collections.Generic;
using System.Linq;
using Termorai.Constants;
using Termorai.Enums;
using Termorai.Models.Conversations;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Termorai.Entities.Conversations;

/// <summary>
/// A question or an answer. Answers are produced in the background: the message starts pending, the worker retrieves
/// passages, asks the local model and stores the answer with the passages it really cited. When the passages do not
/// support an answer the message says so (<see cref="InsufficientEvidence"/>) instead of answering.
/// </summary>
public class ConversationMessage : CreationAuditedAggregateRoot<Guid>, IMultiTenant
{
    private readonly List<MessageCitation> _citations = [];

    public Guid? TenantId { get; private set; }
    public Guid ConversationId { get; private set; }
    public Guid UserId { get; private set; }
    public MessageRole Role { get; private set; }
    public string Content { get; private set; } = string.Empty;

    /// <summary>For an answer: the question it answers.</summary>
    public Guid? QuestionId { get; private set; }

    public AnswerStatus Status { get; private set; }
    public int AttemptCount { get; private set; }
    public DateTime NextAttemptAt { get; private set; }
    public DateTime? StartedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public string? FailureCode { get; private set; }
    public bool InsufficientEvidence { get; private set; }
    public string? Model { get; private set; }
    public string? PromptVersion { get; private set; }
    public IReadOnlyCollection<MessageCitation> Citations => _citations.AsReadOnly();

    protected ConversationMessage()
    {
    }

    private ConversationMessage(Guid id, Guid tenantId, Guid conversationId, Guid userId, MessageRole role, DateTime now) : base(id)
    {
        TenantId = Check.NotDefaultOrNull<Guid>(tenantId, nameof(tenantId));
        ConversationId = Check.NotDefaultOrNull<Guid>(conversationId, nameof(conversationId));
        UserId = Check.NotDefaultOrNull<Guid>(userId, nameof(userId));
        Role = role;
        NextAttemptAt = now;
    }

    internal static ConversationMessage CreateQuestion(Guid id, Guid tenantId, Guid conversationId, Guid userId, string question, DateTime now)
    {
        return new ConversationMessage(id, tenantId, conversationId, userId, MessageRole.User, now)
        {
            Content = Check.NotNullOrWhiteSpace(question, nameof(question), ConversationConstants.QuestionMaxLength).Trim(),
            Status = AnswerStatus.Completed,
            CompletedAt = now
        };
    }

    internal static ConversationMessage CreatePendingAnswer(Guid id, Guid tenantId, Guid conversationId, Guid userId, Guid questionId, DateTime now)
    {
        return new ConversationMessage(id, tenantId, conversationId, userId, MessageRole.Assistant, now)
        {
            QuestionId = questionId,
            Status = AnswerStatus.Pending
        };
    }

    public bool IsFinished => Status is AnswerStatus.Completed or AnswerStatus.Failed;

    /// <summary>
    /// Whether every document the message cites is in <paramref name="readableDocumentIds"/>. An answer built on a
    /// document the user can no longer read is withheld, from the user and from the context of later questions.
    /// </summary>
    public bool CitesOnly(IReadOnlySet<Guid> readableDocumentIds) => _citations.All(c => readableDocumentIds.Contains(c.DocumentId));

    public bool CanStart(DateTime now, DateTime staleBefore)
    {
        var isDue = Status == AnswerStatus.Pending && NextAttemptAt <= now;
        var isStale = Status == AnswerStatus.Processing && StartedAt <= staleBefore;
        return Role == MessageRole.Assistant && (isDue || isStale);
    }

    public void Start(DateTime now, DateTime staleBefore)
    {
        if (!CanStart(now, staleBefore))
        {
            throw new BusinessException(ExceptionCodes.Conversation.InvalidState);
        }

        AttemptCount++;
        Status = AnswerStatus.Processing;
        StartedAt = now;
        FailureCode = null;
    }

    /// <param name="citedLabels">Labels the answer cited; only those of the offered sources are kept.</param>
    public void Complete(
        string answer,
        bool insufficientEvidence,
        IReadOnlyCollection<string> citedLabels,
        IReadOnlyList<CitationSource> sources,
        string model,
        string promptVersion,
        Func<Guid> newId,
        DateTime now
    )
    {
        EnsureProcessing();
        var cited = insufficientEvidence
            ? []
            : sources.Where(source => citedLabels.Contains(source.Label, StringComparer.OrdinalIgnoreCase)).ToList();

        // An answer without a single valid citation is not grounded and is reported as insufficient evidence.
        InsufficientEvidence = insufficientEvidence || cited.Count == 0;
        Content = Check.NotNullOrWhiteSpace(answer, nameof(answer)).Trim() is var text && text.Length > ConversationConstants.ContentMaxLength
            ? text[..ConversationConstants.ContentMaxLength]
            : text;
        Model = Check.NotNullOrWhiteSpace(model, nameof(model), ProcessingConstants.ModelNameMaxLength);
        PromptVersion = Check.NotNullOrWhiteSpace(promptVersion, nameof(promptVersion), ProcessingConstants.VersionLabelMaxLength);

        _citations.Clear();
        if (!InsufficientEvidence)
        {
            for (var i = 0; i < cited.Count; i++)
            {
                var source = cited[i];
                _citations.Add(new MessageCitation(
                    newId(), TenantId, Id, source.Label, source.ChunkId, source.DocumentId, source.DocumentVersionId,
                    source.PageNumber, source.SectionHeading, source.Text, i));
            }
        }

        Status = AnswerStatus.Completed;
        CompletedAt = now;
        StartedAt = null;
    }

    /// <summary>Completes without asking the model: nothing the user may read matched the question.</summary>
    public void CompleteWithoutEvidence(string model, string promptVersion, DateTime now)
    {
        EnsureProcessing();
        InsufficientEvidence = true;
        Content = string.Empty;
        Model = Check.NotNullOrWhiteSpace(model, nameof(model), ProcessingConstants.ModelNameMaxLength);
        PromptVersion = Check.NotNullOrWhiteSpace(promptVersion, nameof(promptVersion), ProcessingConstants.VersionLabelMaxLength);
        _citations.Clear();
        Status = AnswerStatus.Completed;
        CompletedAt = now;
        StartedAt = null;
    }

    public void RetryOrFail(string failureCode, DateTime now)
    {
        EnsureProcessing();
        if (AttemptCount >= ConversationConstants.MaxAttemptCount)
        {
            Fail(failureCode, now);
            return;
        }

        FailureCode = SafeCode(failureCode);
        NextAttemptAt = now.AddMinutes(Math.Pow(2, AttemptCount - 1));
        StartedAt = null;
        Status = AnswerStatus.Pending;
    }

    public void Fail(string failureCode, DateTime now)
    {
        EnsureProcessing();
        FailureCode = SafeCode(failureCode);
        Status = AnswerStatus.Failed;
        StartedAt = null;
        CompletedAt = now;
    }

    private void EnsureProcessing()
    {
        if (Status != AnswerStatus.Processing)
        {
            throw new BusinessException(ExceptionCodes.Conversation.InvalidState);
        }
    }

    private static string SafeCode(string failureCode)
    {
        var code = Check.NotNullOrWhiteSpace(failureCode, nameof(failureCode));
        return code.Length <= ConversationConstants.FailureCodeMaxLength ? code : code[..ConversationConstants.FailureCodeMaxLength];
    }
}
