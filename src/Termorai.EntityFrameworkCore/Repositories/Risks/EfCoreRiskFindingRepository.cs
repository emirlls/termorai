using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Termorai.Entities.Risks;
using Termorai.EntityFrameworkCore;
using Termorai.Enums;
using Termorai.Extensions;
using Termorai.Models.Collections;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Termorai.Repositories.Risks;

public class EfCoreRiskFindingRepository
    : EfCoreRepository<ITermoraiDbContext, RiskFinding, Guid>, IRiskFindingRepository
{
    public EfCoreRiskFindingRepository(IDbContextProvider<ITermoraiDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<List<RiskFinding>> GetListByVersionAsync(Guid documentVersionId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(f => f.DocumentVersionId == documentVersionId)
            .OrderByDescending(f => f.Severity)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<List<RiskFinding>> GetListInScopeAsync(
        CollectionAccessScope scope,
        RiskFindingStatus? status,
        RiskSeverity? minSeverity,
        Guid? assigneeUserId,
        int skipCount,
        int maxResultCount,
        CancellationToken cancellationToken = default
    )
    {
        return await (await FilterAsync(scope, status, minSeverity, assigneeUserId))
            .OrderByDescending(f => f.Severity)
            .ThenByDescending(f => f.CreationTime)
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<long> GetCountInScopeAsync(
        CollectionAccessScope scope,
        RiskFindingStatus? status,
        RiskSeverity? minSeverity,
        Guid? assigneeUserId,
        CancellationToken cancellationToken = default
    )
    {
        return await (await FilterAsync(scope, status, minSeverity, assigneeUserId)).LongCountAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<Dictionary<RiskSeverity, int>> GetOpenCountsBySeverityInScopeAsync(
        CollectionAccessScope scope,
        CancellationToken cancellationToken = default
    )
    {
        return await (await FilterAsync(scope, RiskFindingStatus.Open, null, null))
            .GroupBy(f => f.Severity)
            .Select(g => new { Severity = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Severity, x => x.Count, GetCancellationToken(cancellationToken));
    }

    public async Task DeleteByDocumentAsync(Guid documentId, CancellationToken cancellationToken = default)
    {
        await DeleteDirectAsync(f => f.DocumentId == documentId, GetCancellationToken(cancellationToken));
    }

    /// <summary>Findings of the current version of documents inside the scope; archived documents are left out.</summary>
    private async Task<IQueryable<RiskFinding>> FilterAsync(
        CollectionAccessScope scope,
        RiskFindingStatus? status,
        RiskSeverity? minSeverity,
        Guid? assigneeUserId
    )
    {
        var dbContext = await GetDbContextAsync();
        var currentVersions = dbContext.ContractDocuments
            .InScope(scope)
            .Where(d => d.Status != DocumentStatus.Archived && d.CurrentVersionId != null)
            .Select(d => d.CurrentVersionId!.Value);

        return (await GetQueryableAsync())
            .Where(f => currentVersions.Contains(f.DocumentVersionId))
            .Where(f => status == null || f.Status == status)
            .Where(f => minSeverity == null || f.Severity >= minSeverity)
            .Where(f => assigneeUserId == null || f.AssigneeUserId == assigneeUserId);
    }
}
