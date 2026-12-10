using System;
using System.Collections.Generic;
using System.Linq;
using Termorai.Constants;
using Termorai.Enums;
using Termorai.Extensions;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Termorai.Entities.Collections;

/// <summary>
/// A group of documents inside a workspace: contracts (suppliers, employment, NDAs ...) or general documents
/// (policies, procedures). Roles with view-all see every collection; collection-limited roles (reviewers, readers) see
/// it when they were added as members or when it is visible to all members.
/// </summary>
public class Collection : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    private readonly List<CollectionMember> _members = [];

    public Guid? TenantId { get; private set; }
    public string Name { get; private set; } = default!;
    public string? Description { get; private set; }
    public ContractCategory Category { get; private set; }
    public CollectionKind Kind { get; private set; }
    public CollectionVisibility Visibility { get; private set; }

    /// <summary>New documents of the collection get a review task in Draft automatically.</summary>
    public bool RequiresReview { get; private set; }

    public bool IsArchived { get; private set; }
    public DateTime? ArchivedAt { get; private set; }
    public IReadOnlyCollection<CollectionMember> Members => _members.AsReadOnly();

    protected Collection()
    {
    }

    internal Collection(
        Guid id,
        Guid tenantId,
        string name,
        string? description,
        ContractCategory category,
        CollectionKind kind,
        CollectionVisibility visibility,
        bool requiresReview
    ) : base(id)
    {
        TenantId = Check.NotDefaultOrNull<Guid>(tenantId, nameof(tenantId));
        Kind = Enum.IsDefined(kind) ? kind : throw new ArgumentOutOfRangeException(nameof(kind));
        Update(name, description, category, visibility, requiresReview);
    }

    /// <summary>Contract analysis (fields, risk rules) runs only for contract collections.</summary>
    public bool AnalyzesContracts => Kind == CollectionKind.Contracts;

    /// <summary>The kind is not changed here: the documents already processed would no longer match it.</summary>
    internal void Update(string name, string? description, ContractCategory category, CollectionVisibility visibility, bool requiresReview)
    {
        EnsureNotArchived();
        Name = Check.NotNullOrWhiteSpace(name, nameof(name), CollectionConstants.NameMaxLength).Trim();
        Description = Check.Length(description.TrimToNull(), nameof(description), CollectionConstants.DescriptionMaxLength);
        if (!Enum.IsDefined(category))
        {
            throw new ArgumentOutOfRangeException(nameof(category));
        }

        Category = category;
        Visibility = Enum.IsDefined(visibility) ? visibility : throw new ArgumentOutOfRangeException(nameof(visibility));
        RequiresReview = requiresReview;
    }

    public void Archive(DateTime now)
    {
        if (IsArchived)
        {
            return;
        }

        IsArchived = true;
        ArchivedAt = now;
    }

    public bool HasMember(Guid userId) => _members.Any(m => m.UserId == userId);

    /// <summary>Replaces the members with the given users; the caller has checked they belong to the workspace.</summary>
    internal void SetMembers(IReadOnlyCollection<Guid> userIds, DateTime now)
    {
        EnsureNotArchived();
        var distinct = userIds.Where(id => id != Guid.Empty).Distinct().ToList();
        if (distinct.Count > CollectionConstants.MaxMembers)
        {
            throw new BusinessException(ExceptionCodes.Collection.TooManyMembers);
        }

        _members.RemoveAll(m => !distinct.Contains(m.UserId));
        foreach (var userId in distinct.Where(id => !HasMember(id)))
        {
            _members.Add(new CollectionMember(Id, TenantId, userId, now));
        }
    }

    public void EnsureNotArchived()
    {
        if (IsArchived)
        {
            throw new BusinessException(ExceptionCodes.Collection.Archived);
        }
    }
}
