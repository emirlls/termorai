using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Termorai.Entities.Processing;
using Termorai.EntityFrameworkCore;
using Termorai.Enums;
using Termorai.Extensions;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.MultiTenancy;

namespace Termorai.Repositories.Processing;

public class EfCoreDocumentProcessingRunRepository
    : EfCoreRepository<ITermoraiDbContext, DocumentProcessingRun, Guid>, IDocumentProcessingRunRepository
{
    public EfCoreDocumentProcessingRunRepository(IDbContextProvider<ITermoraiDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public override async Task<IQueryable<DocumentProcessingRun>> WithDetailsAsync()
    {
        return (await GetQueryableAsync()).IncludeDetails();
    }

    public async Task<DocumentProcessingRun?> FindByVersionAsync(
        Guid documentVersionId,
        bool includeDetails = false,
        CancellationToken cancellationToken = default
    )
    {
        return await (await GetQueryableAsync())
            .IncludeDetails(includeDetails)
            .FirstOrDefaultAsync(r => r.DocumentVersionId == documentVersionId, GetCancellationToken(cancellationToken));
    }

    public async Task<List<DocumentProcessingRun>> GetListByDocumentAsync(Guid documentId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(r => r.DocumentId == documentId)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<List<Guid>> GetDueIdsAcrossTenantsAsync(
        DateTime now,
        DateTime staleBefore,
        int maxResultCount,
        CancellationToken cancellationToken = default
    )
    {
        using (DataFilter.Disable<IMultiTenant>())
        {
            return await (await GetQueryableAsync())
                .Where(r => (r.Status == ProcessingRunStatus.Pending && r.NextAttemptAt <= now)
                            || (r.Status == ProcessingRunStatus.Processing && r.StartedAt <= staleBefore))
                .OrderBy(r => r.NextAttemptAt)
                .Select(r => r.Id)
                .Take(maxResultCount)
                .ToListAsync(GetCancellationToken(cancellationToken));
        }
    }

    public async Task<Dictionary<ProcessingRunStatus, int>> GetStatusCountsAsync(CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .GroupBy(r => r.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Status, x => x.Count, GetCancellationToken(cancellationToken));
    }

    public async Task<List<DocumentProcessingRun>> GetRecentFailedAsync(int maxResultCount, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(r => r.Status == ProcessingRunStatus.Failed || r.Status == ProcessingRunStatus.CompletedWithWarnings)
            .OrderByDescending(r => r.CompletedAt)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
