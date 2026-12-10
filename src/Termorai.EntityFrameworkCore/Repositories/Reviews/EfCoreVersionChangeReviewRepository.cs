using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Termorai.Entities.Reviews;
using Termorai.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Termorai.Repositories.Reviews;

public class EfCoreVersionChangeReviewRepository
    : EfCoreRepository<ITermoraiDbContext, VersionChangeReview, Guid>, IVersionChangeReviewRepository
{
    public EfCoreVersionChangeReviewRepository(IDbContextProvider<ITermoraiDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<List<VersionChangeReview>> GetListAsync(Guid baseVersionId, Guid targetVersionId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(r => r.BaseVersionId == baseVersionId && r.TargetVersionId == targetVersionId)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task DeleteByDocumentAsync(Guid documentId, CancellationToken cancellationToken = default)
    {
        await DeleteDirectAsync(r => r.DocumentId == documentId, GetCancellationToken(cancellationToken));
    }
}
