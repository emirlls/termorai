using System.Threading.Tasks;
using Termorai.Constants;
using Termorai.LiveUpdates;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Threading;
using Volo.Abp.Uow;

namespace Termorai.Workers;

/// <summary>Hourly removal of expired notifications.</summary>
public class NotificationRetentionWorker : AsyncPeriodicBackgroundWorkerBase
{
    public NotificationRetentionWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory)
        : base(timer, serviceScopeFactory)
    {
        Timer.Period = NotificationConstants.CleanupPeriodMilliseconds;
    }

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        var services = workerContext.ServiceProvider;

        await using var handle = await services.GetRequiredService<IAbpDistributedLock>().TryAcquireAsync(NotificationConstants.CleanupLockName);
        if (handle is null)
        {
            return;
        }

        using var unitOfWork = services.GetRequiredService<IUnitOfWorkManager>().Begin(requiresNew: true);
        await services.GetRequiredService<NotificationCleaner>().DeleteExpiredAsync(workerContext.CancellationToken);
        await unitOfWork.CompleteAsync(workerContext.CancellationToken);
    }
}
