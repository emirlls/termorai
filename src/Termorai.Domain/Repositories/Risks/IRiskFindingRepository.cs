using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Entities.Risks;
using Termorai.Enums;
using Termorai.Models.Collections;
using Volo.Abp.Domain.Repositories;

namespace Termorai.Repositories.Risks;

public interface IRiskFindingRepository : IRepository<RiskFinding, Guid>
{
    Task<List<RiskFinding>> GetListByVersionAsync(Guid documentVersionId, CancellationToken cancellationToken = default);

    /// <summary>Findings of the documents inside the scope (current versions only), filtered and newest first.</summary>
    Task<List<RiskFinding>> GetListInScopeAsync(
        CollectionAccessScope scope,
        RiskFindingStatus? status,
        RiskSeverity? minSeverity,
        Guid? assigneeUserId,
        int skipCount,
        int maxResultCount,
        CancellationToken cancellationToken = default);

    Task<long> GetCountInScopeAsync(
        CollectionAccessScope scope,
        RiskFindingStatus? status,
        RiskSeverity? minSeverity,
        Guid? assigneeUserId,
        CancellationToken cancellationToken = default);

    Task<Dictionary<RiskSeverity, int>> GetOpenCountsBySeverityInScopeAsync(CollectionAccessScope scope, CancellationToken cancellationToken = default);

    Task DeleteByDocumentAsync(Guid documentId, CancellationToken cancellationToken = default);
}
