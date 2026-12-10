using System;
using Termorai.Constants;
using Termorai.Enums;
using Termorai.Extensions;
using Volo.Abp;
using Volo.Abp.Domain.Entities;
using Volo.Abp.MultiTenancy;

namespace Termorai.Entities.Audit;

/// <summary>
/// An append-only record of a business action in a workspace: who, what, on which document or collection, when.
/// Details are short and never contain document text or credentials.
/// </summary>
public class ContractAuditEntry : Entity<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid ActorUserId { get; private set; }
    public AuditAction Action { get; private set; }
    public Guid? CollectionId { get; private set; }
    public Guid? DocumentId { get; private set; }
    public Guid? TargetId { get; private set; }
    public string? Details { get; private set; }
    public DateTime OccurredAt { get; private set; }

    protected ContractAuditEntry()
    {
    }

    public ContractAuditEntry(
        Guid id,
        Guid tenantId,
        Guid actorUserId,
        AuditAction action,
        Guid? collectionId,
        Guid? documentId,
        Guid? targetId,
        string? details,
        DateTime occurredAt
    ) : base(id)
    {
        TenantId = Check.NotDefaultOrNull<Guid>(tenantId, nameof(tenantId));
        ActorUserId = Check.NotDefaultOrNull<Guid>(actorUserId, nameof(actorUserId));
        Action = action;
        CollectionId = collectionId;
        DocumentId = documentId;
        TargetId = targetId;
        var clean = details.TrimToNull();
        Details = clean is { Length: > AuditConstants.DetailsMaxLength } ? clean[..AuditConstants.DetailsMaxLength] : clean;
        OccurredAt = occurredAt;
    }
}
