using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Entities.Notifications;
using Termorai.EntityFrameworkCore;
using Termorai.Repositories.Notifications;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Termorai.Repositories.Notifications;

public class EfCoreNotificationRepository : EfCoreRepository<ITermoraiDbContext, Notification, Guid>, INotificationRepository
{
    public EfCoreNotificationRepository(IDbContextProvider<ITermoraiDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<List<Notification>> GetOwnedListAsync(Guid userId, int maxCount, CancellationToken cancellationToken = default)
    {
        return await (await GetOwnedQueryAsync(userId))
            .OrderByDescending(n => n.CreationTime)
            .Take(maxCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<int> GetUnreadCountAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await (await GetOwnedQueryAsync(userId)).CountAsync(n => n.ReadTime == null, GetCancellationToken(cancellationToken));
    }

    public async Task<Notification?> FindOwnedAsync(Guid id, Guid userId, CancellationToken cancellationToken = default)
    {
        return await (await GetOwnedQueryAsync(userId)).FirstOrDefaultAsync(n => n.Id == id, GetCancellationToken(cancellationToken));
    }

    public async Task<List<Notification>> GetUnreadOwnedListAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await (await GetOwnedQueryAsync(userId)).Where(n => n.ReadTime == null).ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<int> DeleteOlderThanAsync(DateTime before, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .IgnoreQueryFilters()
            .Where(n => n.CreationTime < before)
            .ExecuteDeleteAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<int> DeleteOwnedAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await (await GetOwnedQueryAsync(userId)).ExecuteDeleteAsync(GetCancellationToken(cancellationToken));
    }

    private async Task<IQueryable<Notification>> GetOwnedQueryAsync(Guid userId)
    {
        return (await GetQueryableAsync()).IgnoreQueryFilters().Where(n => n.UserId == userId);
    }
}
