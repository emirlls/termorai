using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Entities.Audit;
using Termorai.Enums;
using Volo.Abp.Domain.Repositories;

namespace Termorai.Repositories.Audit;

public interface IContractAuditEntryRepository : IRepository<ContractAuditEntry, Guid>
{
    Task<List<ContractAuditEntry>> GetFilteredListAsync(
        AuditAction? action,
        Guid? actorUserId,
        Guid? documentId,
        DateTime? from,
        DateTime? to,
        int skipCount,
        int maxResultCount,
        CancellationToken cancellationToken = default);

    Task<long> GetFilteredCountAsync(
        AuditAction? action,
        Guid? actorUserId,
        Guid? documentId,
        DateTime? from,
        DateTime? to,
        CancellationToken cancellationToken = default);

    /// <summary>Entries of every workspace, or of <paramref name="tenantId"/> only, newest first; for the platform administrator.</summary>
    Task<List<ContractAuditEntry>> GetFilteredListAcrossTenantsAsync(
        Guid? tenantId,
        AuditAction? action,
        Guid? actorUserId,
        DateTime? from,
        DateTime? to,
        int skipCount,
        int maxResultCount,
        CancellationToken cancellationToken = default);

    Task<long> GetFilteredCountAcrossTenantsAsync(
        Guid? tenantId,
        AuditAction? action,
        Guid? actorUserId,
        DateTime? from,
        DateTime? to,
        CancellationToken cancellationToken = default);
}
