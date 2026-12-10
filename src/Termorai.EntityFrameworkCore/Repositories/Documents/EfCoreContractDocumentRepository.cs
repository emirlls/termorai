using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Termorai.Entities.Documents;
using Termorai.EntityFrameworkCore;
using Termorai.Enums;
using Termorai.Extensions;
using Termorai.Models.Collections;
using Termorai.Models.Documents;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Termorai.Repositories.Documents;

public class EfCoreContractDocumentRepository
    : EfCoreRepository<ITermoraiDbContext, ContractDocument, Guid>, IContractDocumentRepository
{
    public EfCoreContractDocumentRepository(IDbContextProvider<ITermoraiDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<ContractDocument?> FindInScopeAsync(Guid id, CollectionAccessScope scope, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .InScope(scope)
            .FirstOrDefaultAsync(d => d.Id == id, GetCancellationToken(cancellationToken));
    }

    public async Task<List<ContractDocument>> GetListInScopeAsync(
        CollectionAccessScope scope,
        DocumentListFilter filter,
        int skipCount,
        int maxResultCount,
        CancellationToken cancellationToken = default
    )
    {
        return await Filter(await GetQueryableAsync(), scope, filter)
            .OrderByDescending(d => d.LastModificationTime ?? d.CreationTime)
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<long> GetCountInScopeAsync(CollectionAccessScope scope, DocumentListFilter filter, CancellationToken cancellationToken = default)
    {
        return await Filter(await GetQueryableAsync(), scope, filter).LongCountAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<List<Guid>> GetIdsInScopeAsync(
        CollectionAccessScope scope,
        IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken = default
    )
    {
        return await (await GetQueryableAsync())
            .InScope(scope)
            .Where(d => ids.Contains(d.Id) && d.Status != DocumentStatus.Archived)
            .Select(d => d.Id)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<List<ContractDocument>> GetSearchableInScopeAsync(
        CollectionAccessScope scope,
        IReadOnlyCollection<DocumentStatus> statuses,
        Guid? documentId,
        CancellationToken cancellationToken = default
    )
    {
        return await (await GetQueryableAsync())
            .InScope(scope)
            .Where(d => statuses.Contains(d.Status) && (documentId == null || d.Id == documentId))
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<Dictionary<DocumentStatus, int>> GetStatusCountsInScopeAsync(
        CollectionAccessScope scope,
        CancellationToken cancellationToken = default
    )
    {
        return await (await GetQueryableAsync())
            .InScope(scope)
            .GroupBy(d => d.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Status, x => x.Count, GetCancellationToken(cancellationToken));
    }

    public async Task<List<ContractDocument>> GetArchivedBeforeAsync(
        DateTime archivedBefore,
        int maxResultCount,
        CancellationToken cancellationToken = default
    )
    {
        return await (await GetQueryableAsync())
            .Where(d => d.Status == DocumentStatus.Archived && d.ArchivedAt < archivedBefore)
            .OrderBy(d => d.ArchivedAt)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    private static IQueryable<ContractDocument> Filter(IQueryable<ContractDocument> query, CollectionAccessScope scope, DocumentListFilter filter)
    {
        var text = filter.Text?.Trim().ToUpper();
        return query
            .InScope(scope)
            .Where(d => filter.CollectionId == null || d.CollectionId == filter.CollectionId)
            .Where(d => filter.Status == null || d.Status == filter.Status)
            .Where(d => filter.IncludeArchived || filter.Status == DocumentStatus.Archived || d.Status != DocumentStatus.Archived)
            .Where(d => string.IsNullOrEmpty(text) || d.Title.ToUpper().Contains(text));
    }
}
