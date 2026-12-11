using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Termorai.Entities.Obligations;
using Termorai.EntityFrameworkCore;
using Termorai.Enums;
using Termorai.Extensions;
using Termorai.Models.Collections;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Termorai.Repositories.Obligations;

public class EfCoreObligationProposalRepository : EfCoreRepository<ITermoraiDbContext, ObligationProposal, Guid>, IObligationProposalRepository
{
    public EfCoreObligationProposalRepository(IDbContextProvider<ITermoraiDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<List<ObligationProposal>> GetListByDocumentAsync(Guid documentId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(p => p.DocumentId == documentId)
            .OrderBy(p => p.CreationTime)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<List<ObligationProposal>> GetListInScopeAsync(
        CollectionAccessScope scope,
        ObligationProposalStatus? status,
        bool openOnly,
        Guid? documentId,
        int skipCount,
        int maxResultCount,
        CancellationToken cancellationToken = default
    )
    {
        return await (await FilterAsync(scope, status, openOnly, documentId))
            .OrderByDescending(p => p.CreationTime)
            .ThenBy(p => p.DocumentId)
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<long> GetCountInScopeAsync(
        CollectionAccessScope scope,
        ObligationProposalStatus? status,
        bool openOnly,
        Guid? documentId,
        CancellationToken cancellationToken = default
    )
    {
        return await (await FilterAsync(scope, status, openOnly, documentId)).LongCountAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<List<ObligationProposal>> GetListByObligationAsync(Guid obligationId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync()).Where(p => p.ObligationId == obligationId).ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task DeleteByDocumentAsync(Guid documentId, CancellationToken cancellationToken = default)
    {
        await DeleteDirectAsync(p => p.DocumentId == documentId, GetCancellationToken(cancellationToken));
    }

    private async Task<IQueryable<ObligationProposal>> FilterAsync(CollectionAccessScope scope, ObligationProposalStatus? status, bool openOnly, Guid? documentId)
    {
        var dbContext = await GetDbContextAsync();
        var readable = dbContext.ContractDocuments
            .Where(d => d.Status != DocumentStatus.Archived)
            .InScope(scope)
            .Select(d => d.Id);
        return (await GetQueryableAsync())
            .Where(p => readable.Contains(p.DocumentId))
            .Where(p => documentId == null || p.DocumentId == documentId)
            .Where(p => status == null || p.Status == status)
            .Where(p => !openOnly || p.Status == ObligationProposalStatus.Pending || p.Status == ObligationProposalStatus.NeedsReview);
    }
}
