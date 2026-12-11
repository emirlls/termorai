using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Termorai.Constants;
using Termorai.Obligations;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.DistributedLocking;
using Volo.Abp.MultiTenancy;
using Volo.Abp.TenantManagement;
using Volo.Abp.Threading;
using Volo.Abp.Uow;

namespace Termorai.Workers;

/// <summary>Hourly obligation reminders, one workspace at a time; each reminder is sent once per due date.</summary>
public class ObligationReminderWorker : AsyncPeriodicBackgroundWorkerBase
{
    public ObligationReminderWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory)
        : base(timer, serviceScopeFactory)
    {
        Timer.Period = ObligationConstants.ReminderPeriodMilliseconds;
    }

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        var services = workerContext.ServiceProvider;
        await using var handle = await services.GetRequiredService<IAbpDistributedLock>().TryAcquireAsync(ObligationConstants.ReminderLockName);
        if (handle is null)
        {
            return;
        }

        var unitOfWorkManager = services.GetRequiredService<IUnitOfWorkManager>();
        var currentTenant = services.GetRequiredService<ICurrentTenant>();

        Guid[] tenantIds;
        using (var unitOfWork = unitOfWorkManager.Begin(requiresNew: true, isTransactional: false))
        {
            tenantIds = [.. (await services.GetRequiredService<ITenantRepository>().GetListAsync()).ConvertAll(t => t.Id)];
            await unitOfWork.CompleteAsync();
        }

        foreach (var tenantId in tenantIds)
        {
            using (currentTenant.Change(tenantId))
            {
                using var unitOfWork = unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
                await services.GetRequiredService<ObligationReminder>().SendDueAsync(workerContext.CancellationToken);
                await unitOfWork.CompleteAsync(workerContext.CancellationToken);
            }
        }
    }
}
