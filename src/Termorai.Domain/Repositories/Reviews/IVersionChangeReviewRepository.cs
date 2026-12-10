using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Entities.Reviews;
using Volo.Abp.Domain.Repositories;

namespace Termorai.Repositories.Reviews;

public interface IVersionChangeReviewRepository : IRepository<VersionChangeReview, Guid>
{
    Task<List<VersionChangeReview>> GetListAsync(Guid baseVersionId, Guid targetVersionId, CancellationToken cancellationToken = default);

    Task DeleteByDocumentAsync(Guid documentId, CancellationToken cancellationToken = default);
}
