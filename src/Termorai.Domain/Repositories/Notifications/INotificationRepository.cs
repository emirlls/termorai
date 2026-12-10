using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Entities.Notifications;
using Volo.Abp.Domain.Repositories;

namespace Termorai.Repositories.Notifications;

/// <summary>A user's notifications come from every workspace, so these queries look past the tenant filter.</summary>
public interface INotificationRepository : IRepository<Notification, Guid>
{
    /// <summary>Newest first.</summary>
    Task<List<Notification>> GetOwnedListAsync(Guid userId, int maxCount, CancellationToken cancellationToken = default);

    Task<int> GetUnreadCountAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<Notification?> FindOwnedAsync(Guid id, Guid userId, CancellationToken cancellationToken = default);

    Task<List<Notification>> GetUnreadOwnedListAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<int> DeleteOlderThanAsync(DateTime before, CancellationToken cancellationToken = default);

    Task<int> DeleteOwnedAsync(Guid userId, CancellationToken cancellationToken = default);
}
