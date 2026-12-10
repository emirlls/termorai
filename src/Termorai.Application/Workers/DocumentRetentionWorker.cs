using System;
using System.Threading.Tasks;
using Termorai.Constants;
using Termorai.Documents;
using Termorai.Entities.Workspaces;
using Termorai.Repositories.Documents;
using Termorai.Repositories.Workspaces;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.DistributedLocking;
using Volo.Abp.MultiTenancy;
using Volo.Abp.TenantManagement;
using Volo.Abp.Threading;
using Volo.Abp.Timing;
using Volo.Abp.Uow;

namespace Termorai.Workers;

/// <summary>
/// Deletes archived documents once the workspace's retention period has passed, with every derived record, in
/// small batches per workspace.
/// </summary>
public class DocumentRetentionWorker : AsyncPeriodicBackgroundWorkerBase
{
    public DocumentRetentionWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory)
        : base(timer, serviceScopeFactory)
    {
        Timer.Period = RetentionConstants.WorkerPeriodMilliseconds;
    }

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        var services = workerContext.ServiceProvider;
        await using var handle = await services.GetRequiredService<IAbpDistributedLock>().TryAcquireAsync(RetentionConstants.WorkerLockName);
        if (handle is null)
        {
            return;
        }

        var unitOfWorkManager = services.GetRequiredService<IUnitOfWorkManager>();
        var currentTenant = services.GetRequiredService<ICurrentTenant>();
        var clock = services.GetRequiredService<IClock>();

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
                var settings = await services.GetRequiredService<IWorkspaceSettingsRepository>().FindCurrentAsync(workerContext.CancellationToken);
                var retentionDays = settings?.ArchivedRetentionDays ?? WorkspaceSettings.Defaults.ArchivedRetentionDays;
                var documents = await services.GetRequiredService<IContractDocumentRepository>()
                    .GetArchivedBeforeAsync(clock.Now.AddDays(-retentionDays), RetentionConstants.BatchSize, workerContext.CancellationToken);
                var purger = services.GetRequiredService<DocumentPurger>();
                foreach (var document in documents)
                {
                    await purger.PurgeAsync(document, workerContext.CancellationToken);
                }

                await unitOfWork.CompleteAsync(workerContext.CancellationToken);
            }
        }
    }
}
