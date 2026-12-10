using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Termorai.Entities.Audit;
using Termorai.EntityFrameworkCore;
using Termorai.Enums;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Termorai.Repositories.Audit;

public class EfCoreContractAuditEntryRepository
    : EfCoreRepository<ITermoraiDbContext, ContractAuditEntry, Guid>, IContractAuditEntryRepository
{
    public EfCoreContractAuditEntryRepository(IDbContextProvider<ITermoraiDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<List<ContractAuditEntry>> GetFilteredListAsync(
        AuditAction? action,
        Guid? actorUserId,
        Guid? documentId,
        DateTime? from,
        DateTime? to,
        int skipCount,
        int maxResultCount,
        CancellationToken cancellationToken = default
    )
    {
        return await Filter(await GetQueryableAsync(), action, actorUserId, documentId, from, to)
            .OrderByDescending(e => e.OccurredAt)
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<long> GetFilteredCountAsync(
        AuditAction? action,
        Guid? actorUserId,
        Guid? documentId,
        DateTime? from,
        DateTime? to,
        CancellationToken cancellationToken = default
    )
    {
        return await Filter(await GetQueryableAsync(), action, actorUserId, documentId, from, to)
            .LongCountAsync(GetCancellationToken(cancellationToken));
    }

    private static IQueryable<ContractAuditEntry> Filter(
        IQueryable<ContractAuditEntry> query,
        AuditAction? action,
        Guid? actorUserId,
        Guid? documentId,
        DateTime? from,
        DateTime? to
    )
    {
        return query
            .Where(e => action == null || e.Action == action)
            .Where(e => actorUserId == null || e.ActorUserId == actorUserId)
            .Where(e => documentId == null || e.DocumentId == documentId)
            .Where(e => from == null || e.OccurredAt >= from)
            .Where(e => to == null || e.OccurredAt <= to);
    }
}
