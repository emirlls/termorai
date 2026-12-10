using System;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Termorai.Entities.Collections;

/// <summary>A user given access to one collection. Changed only through <see cref="Collection"/>.</summary>
public class CollectionMember : Entity, IMultiTenant
{
    public Guid CollectionId { get; private set; }
    public Guid? TenantId { get; private set; }
    public Guid UserId { get; private set; }
    public DateTime AddedAt { get; private set; }

    protected CollectionMember()
    {
    }

    internal CollectionMember(Guid collectionId, Guid? tenantId, Guid userId, DateTime addedAt)
    {
        CollectionId = collectionId;
        TenantId = tenantId;
        UserId = userId;
        AddedAt = addedAt;
    }

    public override object[] GetKeys() => [CollectionId, UserId];
}
