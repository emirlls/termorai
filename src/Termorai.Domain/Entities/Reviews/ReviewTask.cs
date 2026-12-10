using System;
using System.Collections.Generic;
using System.Linq;
using Termorai.Constants;
using Termorai.Enums;
using Termorai.Extensions;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Termorai.Entities.Reviews;

/// <summary>
/// The review of one document version. Transitions are explicit and validated here; every transition is recorded
/// with its actor and note. Only the assignee decides (approve, reject, request changes).
/// </summary>
public class ReviewTask : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    private static readonly Dictionary<ReviewTaskStatus, ReviewTaskStatus[]> AllowedTransitions = new()
    {
        [ReviewTaskStatus.Draft] = [ReviewTaskStatus.InReview, ReviewTaskStatus.Archived],
        [ReviewTaskStatus.InReview] = [ReviewTaskStatus.ChangesRequested, ReviewTaskStatus.Approved, ReviewTaskStatus.Rejected],
        [ReviewTaskStatus.ChangesRequested] = [ReviewTaskStatus.InReview],
        [ReviewTaskStatus.Approved] = [ReviewTaskStatus.Archived],
        [ReviewTaskStatus.Rejected] = [ReviewTaskStatus.Archived],
        [ReviewTaskStatus.Archived] = []
    };

    private static readonly ReviewTaskStatus[] Decisions =
        [ReviewTaskStatus.ChangesRequested, ReviewTaskStatus.Approved, ReviewTaskStatus.Rejected];

    private readonly List<ReviewComment> _comments = [];
    private readonly List<ReviewStateChange> _stateChanges = [];

    public Guid? TenantId { get; private set; }
    public Guid DocumentId { get; private set; }
    public Guid DocumentVersionId { get; private set; }
    public Guid CollectionId { get; private set; }
    public string Title { get; private set; } = default!;
    public ReviewTaskStatus Status { get; private set; }
    public Guid? AssigneeUserId { get; private set; }
    public DateTime? DueDate { get; private set; }
    public IReadOnlyCollection<ReviewComment> Comments => _comments.AsReadOnly();
    public IReadOnlyCollection<ReviewStateChange> StateChanges => _stateChanges.AsReadOnly();

    protected ReviewTask()
    {
    }

    public ReviewTask(
        Guid id,
        Guid tenantId,
        Guid documentId,
        Guid documentVersionId,
        Guid collectionId,
        string title,
        Guid? assigneeUserId,
        DateTime? dueDate
    ) : base(id)
    {
        TenantId = Check.NotDefaultOrNull<Guid>(tenantId, nameof(tenantId));
        DocumentId = Check.NotDefaultOrNull<Guid>(documentId, nameof(documentId));
        DocumentVersionId = Check.NotDefaultOrNull<Guid>(documentVersionId, nameof(documentVersionId));
        CollectionId = Check.NotDefaultOrNull<Guid>(collectionId, nameof(collectionId));
        Title = Check.NotNullOrWhiteSpace(title, nameof(title), ReviewConstants.TitleMaxLength).Trim();
        Status = ReviewTaskStatus.Draft;
        AssigneeUserId = assigneeUserId;
        DueDate = dueDate;
    }

    public static bool IsAllowed(ReviewTaskStatus from, ReviewTaskStatus to) =>
        AllowedTransitions.TryGetValue(from, out var targets) && targets.Contains(to);

    public void Assign(Guid? assigneeUserId, DateTime? dueDate)
    {
        EnsureNotArchived();
        AssigneeUserId = assigneeUserId;
        DueDate = dueDate;
    }

    public void TransitionTo(ReviewTaskStatus target, Guid userId, string? note, DateTime now, Guid changeId)
    {
        if (!IsAllowed(Status, target))
        {
            throw new BusinessException(ExceptionCodes.ReviewTask.InvalidTransition)
                .WithData(ExceptionDataKeys.From, Status.ToString())
                .WithData(ExceptionDataKeys.To, target.ToString());
        }

        if (target == ReviewTaskStatus.InReview && AssigneeUserId is null)
        {
            throw new BusinessException(ExceptionCodes.ReviewTask.AssigneeRequired);
        }

        if (Decisions.Contains(target) && AssigneeUserId != userId)
        {
            throw new BusinessException(ExceptionCodes.ReviewTask.AssigneeOnly);
        }

        var cleanNote = Check.Length(note.TrimToNull(), nameof(note), ReviewConstants.NoteMaxLength);
        _stateChanges.Add(new ReviewStateChange(changeId, TenantId, Id, Status, target, userId, cleanNote, now));
        Status = target;
    }

    public static bool IsDecision(ReviewTaskStatus status) => Decisions.Contains(status);

    public ReviewComment AddComment(Guid commentId, Guid authorUserId, string text, DateTime now)
    {
        EnsureNotArchived();
        if (_comments.Count >= ReviewConstants.MaxComments)
        {
            throw new BusinessException(ExceptionCodes.ReviewTask.CommentLimitReached);
        }

        var comment = new ReviewComment(commentId, TenantId, Id, authorUserId, text, now);
        _comments.Add(comment);
        return comment;
    }

    private void EnsureNotArchived()
    {
        if (Status == ReviewTaskStatus.Archived)
        {
            throw new BusinessException(ExceptionCodes.ReviewTask.InvalidTransition)
                .WithData(ExceptionDataKeys.From, Status.ToString())
                .WithData(ExceptionDataKeys.To, Status.ToString());
        }
    }
}
