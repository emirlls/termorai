using System;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Constants;
using Termorai.Entities.Audit;
using Termorai.Enums;
using Termorai.Repositories.Audit;
using Volo.Abp;
using Volo.Abp.Domain.Services;

namespace Termorai.Managers.Audit;

/// <summary>Writes the audit trail in the caller's unit of work, so an action and its record commit together.</summary>
public class AuditManager : DomainService
{
    private readonly IContractAuditEntryRepository _contractAuditEntryRepository;

    public AuditManager(IContractAuditEntryRepository contractAuditEntryRepository)
    {
        _contractAuditEntryRepository = contractAuditEntryRepository;
    }

    public async Task RecordAsync(
        Guid actorUserId,
        AuditAction action,
        Guid? collectionId = null,
        Guid? documentId = null,
        Guid? targetId = null,
        string? details = null,
        CancellationToken cancellationToken = default
    )
    {
        var tenantId = CurrentTenant.Id ?? throw new BusinessException(ExceptionCodes.Workspace.TenantRequired);
        await _contractAuditEntryRepository.InsertAsync(
            new ContractAuditEntry(GuidGenerator.Create(), tenantId, actorUserId, action, collectionId, documentId, targetId, details, Clock.Now),
            cancellationToken: cancellationToken);
    }
}
