using System;
using Termorai.Constants;
using Termorai.Enums;
using Termorai.Extensions;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Termorai.Entities.Reviews;

/// <summary>
/// A reviewer marked one change between two versions as reviewed. The change is identified by its stable key (the
/// aligned section of the comparison), so the mark survives re-computing the comparison.
/// </summary>
public class VersionChangeReview : CreationAuditedEntity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid DocumentId { get; private set; }
    public Guid BaseVersionId { get; private set; }
    public Guid TargetVersionId { get; private set; }
    public string ChangeKey { get; private set; } = default!;
    public ChangeType ChangeType { get; private set; }
    public Guid ReviewedByUserId { get; private set; }
    public string? Note { get; private set; }
    public DateTime ReviewedAt { get; private set; }

    protected VersionChangeReview()
    {
    }

    public VersionChangeReview(
        Guid id,
        Guid tenantId,
        Guid documentId,
        Guid baseVersionId,
        Guid targetVersionId,
        string changeKey,
        ChangeType changeType,
        Guid reviewedByUserId,
        string? note,
        DateTime reviewedAt
    ) : base(id)
    {
        TenantId = Check.NotDefaultOrNull<Guid>(tenantId, nameof(tenantId));
        DocumentId = documentId;
        BaseVersionId = baseVersionId;
        TargetVersionId = targetVersionId;
        ChangeKey = Check.NotNullOrWhiteSpace(changeKey, nameof(changeKey), ReviewConstants.ChangeKeyMaxLength);
        ChangeType = changeType;
        ReviewedByUserId = reviewedByUserId;
        Note = Check.Length(note.TrimToNull(), nameof(note), ReviewConstants.NoteMaxLength);
        ReviewedAt = reviewedAt;
    }
}
