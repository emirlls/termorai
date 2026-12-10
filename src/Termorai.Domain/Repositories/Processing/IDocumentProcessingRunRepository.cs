using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Entities.Processing;
using Termorai.Enums;
using Volo.Abp.Domain.Repositories;

namespace Termorai.Repositories.Processing;

public interface IDocumentProcessingRunRepository : IRepository<DocumentProcessingRun, Guid>
{
    Task<DocumentProcessingRun?> FindByVersionAsync(Guid documentVersionId, bool includeDetails = false, CancellationToken cancellationToken = default);

    Task<List<DocumentProcessingRun>> GetListByDocumentAsync(Guid documentId, CancellationToken cancellationToken = default);

    /// <summary>Ids of the runs due now (pending and past their next attempt) or stuck in processing, across tenants, oldest first.</summary>
    Task<List<Guid>> GetDueIdsAcrossTenantsAsync(DateTime now, DateTime staleBefore, int maxResultCount, CancellationToken cancellationToken = default);

    /// <summary>Counts of the current workspace's runs by status (admin queue health).</summary>
    Task<Dictionary<ProcessingRunStatus, int>> GetStatusCountsAsync(CancellationToken cancellationToken = default);

    /// <summary>The latest failed runs of the current workspace.</summary>
    Task<List<DocumentProcessingRun>> GetRecentFailedAsync(int maxResultCount, CancellationToken cancellationToken = default);
}
