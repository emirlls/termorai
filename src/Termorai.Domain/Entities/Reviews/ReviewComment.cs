using System;
using Termorai.Constants;
using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Termorai.Entities.Reviews;

/// <summary>A comment on a review task. Changed only through <see cref="ReviewTask"/>.</summary>
public class ReviewComment : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid ReviewTaskId { get; private set; }
    public Guid AuthorUserId { get; private set; }
    public string Text { get; private set; } = default!;
    public DateTime CreatedAt { get; private set; }

    protected ReviewComment()
    {
    }

    internal ReviewComment(Guid id, Guid? tenantId, Guid reviewTaskId, Guid authorUserId, string text, DateTime createdAt) : base(id)
    {
        TenantId = tenantId;
        ReviewTaskId = reviewTaskId;
        AuthorUserId = authorUserId;
        Text = Check.NotNullOrWhiteSpace(text, nameof(text), ReviewConstants.CommentMaxLength).Trim();
        CreatedAt = createdAt;
    }
}
