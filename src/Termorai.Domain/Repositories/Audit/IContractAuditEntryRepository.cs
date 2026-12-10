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
}
