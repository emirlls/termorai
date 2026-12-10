using System.Threading;
using System.Threading.Tasks;
using Termorai.Constants;
using Termorai.Repositories.Notifications;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Timing;

namespace Termorai.LiveUpdates;

/// <summary>Removes notifications older than <see cref="NotificationConstants.RetentionDays"/>.</summary>
public class NotificationCleaner : ITransientDependency
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IClock _clock;

    public NotificationCleaner(INotificationRepository notificationRepository, IClock clock)
    {
        _notificationRepository = notificationRepository;
        _clock = clock;
    }

    public async Task<int> DeleteExpiredAsync(CancellationToken cancellationToken = default)
    {
        return await _notificationRepository.DeleteOlderThanAsync(_clock.Now.AddDays(-NotificationConstants.RetentionDays), cancellationToken);
    }
}
