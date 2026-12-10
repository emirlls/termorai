using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Entities.Reviews;
using Termorai.Enums;
using Termorai.Models.Collections;
using Volo.Abp.Domain.Repositories;

namespace Termorai.Repositories.Reviews;

public interface IReviewTaskRepository : IRepository<ReviewTask, Guid>
{
    Task<ReviewTask?> FindInScopeAsync(Guid id, CollectionAccessScope scope, CancellationToken cancellationToken = default);

    Task<List<ReviewTask>> GetListInScopeAsync(
        CollectionAccessScope scope,
        ReviewTaskStatus? status,
        Guid? assigneeUserId,
        Guid? documentId,
        int skipCount,
        int maxResultCount,
        CancellationToken cancellationToken = default);

    Task<long> GetCountInScopeAsync(
        CollectionAccessScope scope,
        ReviewTaskStatus? status,
        Guid? assigneeUserId,
        Guid? documentId,
        CancellationToken cancellationToken = default);

    Task DeleteByDocumentAsync(Guid documentId, CancellationToken cancellationToken = default);
}
