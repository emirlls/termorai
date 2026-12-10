using System.Threading.Tasks;
using Termorai.Constants;
using Termorai.Processors;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Threading;

namespace Termorai.Workers;

/// <summary>
/// Drains the document processing queue one stage at a time, so the CPU-bound local models are never asked for more than they can run.
/// A distributed lock makes sure only one instance does the work when the API is scaled out.
/// </summary>
public class DocumentProcessingWorker : AsyncPeriodicBackgroundWorkerBase
{
    public DocumentProcessingWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory)
        : base(timer, serviceScopeFactory)
    {
        Timer.Period = ProcessingConstants.WorkerPeriodMilliseconds;
    }

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        var services = workerContext.ServiceProvider;

        await using var handle = await services.GetRequiredService<IAbpDistributedLock>().TryAcquireAsync(ProcessingConstants.WorkerLockName);
        if (handle is null)
        {
            return;
        }

        var processor = services.GetRequiredService<DocumentProcessingProcessor>();
        for (var processed = 0; processed < ProcessingConstants.WorkerBatchSize; processed++)
        {
            if (!await processor.ProcessNextAsync(workerContext.CancellationToken))
            {
                return;
            }
        }
    }
}
