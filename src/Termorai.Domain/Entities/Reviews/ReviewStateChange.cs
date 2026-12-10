using System;
using Termorai.Enums;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Termorai.Entities.Reviews;

/// <summary>One status transition of a review task, with who made it and why. Changed only through <see cref="ReviewTask"/>.</summary>
public class ReviewStateChange : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid ReviewTaskId { get; private set; }
    public ReviewTaskStatus FromStatus { get; private set; }
    public ReviewTaskStatus ToStatus { get; private set; }
    public Guid ChangedByUserId { get; private set; }
    public string? Note { get; private set; }
    public DateTime ChangedAt { get; private set; }

    protected ReviewStateChange()
    {
    }

    internal ReviewStateChange(
        Guid id,
        Guid? tenantId,
        Guid reviewTaskId,
        ReviewTaskStatus fromStatus,
        ReviewTaskStatus toStatus,
        Guid changedByUserId,
        string? note,
        DateTime changedAt
    ) : base(id)
    {
        TenantId = tenantId;
        ReviewTaskId = reviewTaskId;
        FromStatus = fromStatus;
        ToStatus = toStatus;
        ChangedByUserId = changedByUserId;
        Note = note;
        ChangedAt = changedAt;
    }
}
