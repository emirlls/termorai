using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Termorai.Entities.Collections;
using Termorai.Enums;
using Termorai.EntityFrameworkCore;
using Termorai.Extensions;
using Termorai.Models.Collections;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Termorai.Repositories.Collections;

public class EfCoreCollectionRepository
    : EfCoreRepository<ITermoraiDbContext, Collection, Guid>, ICollectionRepository
{
    public EfCoreCollectionRepository(IDbContextProvider<ITermoraiDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public override async Task<IQueryable<Collection>> WithDetailsAsync()
    {
        return (await GetQueryableAsync()).IncludeDetails();
    }

    public async Task<Collection?> FindInScopeAsync(
        Guid id,
        CollectionAccessScope scope,
        bool includeDetails = false,
        CancellationToken cancellationToken = default
    )
    {
        return await (await GetQueryableAsync())
            .IncludeDetails(includeDetails)
            .InScope(scope)
            .FirstOrDefaultAsync(c => c.Id == id, GetCancellationToken(cancellationToken));
    }

    public async Task<List<Collection>> GetListInScopeAsync(
        CollectionAccessScope scope,
        bool includeArchived,
        string? filter,
        int skipCount,
        int maxResultCount,
        CancellationToken cancellationToken = default
    )
    {
        return await Filter(await GetQueryableAsync(), scope, includeArchived, filter)
            .OrderBy(c => c.IsArchived)
            .ThenBy(c => c.Name)
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<long> GetCountInScopeAsync(
        CollectionAccessScope scope,
        bool includeArchived,
        string? filter,
        CancellationToken cancellationToken = default
    )
    {
        return await Filter(await GetQueryableAsync(), scope, includeArchived, filter).LongCountAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<List<Guid>> GetReadableIdsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var dbContext = await GetDbContextAsync();
        var memberOf = dbContext.Set<CollectionMember>().Where(m => m.UserId == userId).Select(m => m.CollectionId);
        return await dbContext.Set<Collection>()
            .Where(c => c.Visibility == CollectionVisibility.AllMembers || memberOf.Contains(c.Id))
            .Select(c => c.Id)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<bool> NameExistsAsync(string name, Guid? excludedId, CancellationToken cancellationToken = default)
    {
        var normalized = name.ToUpper();
        return await (await GetQueryableAsync())
            .AnyAsync(c => c.Name.ToUpper() == normalized && c.Id != excludedId, GetCancellationToken(cancellationToken));
    }

    private static IQueryable<Collection> Filter(IQueryable<Collection> query, CollectionAccessScope scope, bool includeArchived, string? filter)
    {
        var text = filter?.Trim().ToUpper();
        return query
            .InScope(scope)
            .Where(c => includeArchived || !c.IsArchived)
            .Where(c => string.IsNullOrEmpty(text) || c.Name.ToUpper().Contains(text));
    }
}
