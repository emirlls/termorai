using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Termorai.Entities.Reviews;
using Termorai.EntityFrameworkCore;
using Termorai.Enums;
using Termorai.Extensions;
using Termorai.Models.Collections;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Termorai.Repositories.Reviews;

public class EfCoreReviewTaskRepository
    : EfCoreRepository<ITermoraiDbContext, ReviewTask, Guid>, IReviewTaskRepository
{
    public EfCoreReviewTaskRepository(IDbContextProvider<ITermoraiDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public override async Task<IQueryable<ReviewTask>> WithDetailsAsync()
    {
        return (await GetQueryableAsync()).IncludeDetails();
    }

    public async Task<ReviewTask?> FindInScopeAsync(Guid id, CollectionAccessScope scope, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .IncludeDetails()
            .Where(t => scope.AllCollections || scope.CollectionIds.Contains(t.CollectionId))
            .FirstOrDefaultAsync(t => t.Id == id, GetCancellationToken(cancellationToken));
    }

    public async Task<List<ReviewTask>> GetListInScopeAsync(
        CollectionAccessScope scope,
        ReviewTaskStatus? status,
        Guid? assigneeUserId,
        Guid? documentId,
        int skipCount,
        int maxResultCount,
        CancellationToken cancellationToken = default
    )
    {
        return await Filter(await GetQueryableAsync(), scope, status, assigneeUserId, documentId)
            .OrderBy(t => t.DueDate == null)
            .ThenBy(t => t.DueDate)
            .ThenByDescending(t => t.CreationTime)
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<long> GetCountInScopeAsync(
        CollectionAccessScope scope,
        ReviewTaskStatus? status,
        Guid? assigneeUserId,
        Guid? documentId,
        CancellationToken cancellationToken = default
    )
    {
        return await Filter(await GetQueryableAsync(), scope, status, assigneeUserId, documentId)
            .LongCountAsync(GetCancellationToken(cancellationToken));
    }

    public async Task DeleteByDocumentAsync(Guid documentId, CancellationToken cancellationToken = default)
    {
        var tasks = await (await GetQueryableAsync())
            .IncludeDetails()
            .Where(t => t.DocumentId == documentId)
            .ToListAsync(GetCancellationToken(cancellationToken));
        await this.HardDeleteAsync(tasks, autoSave: true, GetCancellationToken(cancellationToken));
    }

    private static IQueryable<ReviewTask> Filter(
        IQueryable<ReviewTask> query,
        CollectionAccessScope scope,
        ReviewTaskStatus? status,
        Guid? assigneeUserId,
        Guid? documentId
    )
    {
        return query
            .Where(t => scope.AllCollections || scope.CollectionIds.Contains(t.CollectionId))
            .Where(t => status == null || t.Status == status)
            .Where(t => assigneeUserId == null || t.AssigneeUserId == assigneeUserId)
            .Where(t => documentId == null || t.DocumentId == documentId);
    }
}
