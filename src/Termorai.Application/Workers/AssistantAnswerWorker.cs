using System.Threading.Tasks;
using Termorai.Constants;
using Termorai.Processors;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Threading;

namespace Termorai.Workers;

/// <summary>
/// Produces queued assistant answers one at a time; they go before background extraction at the model gate.
/// A distributed lock makes sure only one instance does the work when the API is scaled out.
/// </summary>
public class AssistantAnswerWorker : AsyncPeriodicBackgroundWorkerBase
{
    public AssistantAnswerWorker(AbpAsyncTimer timer, IServiceScopeFactory serviceScopeFactory)
        : base(timer, serviceScopeFactory)
    {
        Timer.Period = ConversationConstants.WorkerPeriodMilliseconds;
    }

    protected override async Task DoWorkAsync(PeriodicBackgroundWorkerContext workerContext)
    {
        var services = workerContext.ServiceProvider;

        await using var handle = await services.GetRequiredService<IAbpDistributedLock>().TryAcquireAsync(ConversationConstants.WorkerLockName);
        if (handle is null)
        {
            return;
        }

        var processor = services.GetRequiredService<AssistantAnswerProcessor>();
        for (var processed = 0; processed < ConversationConstants.WorkerBatchSize; processed++)
        {
            if (!await processor.ProcessNextAsync(workerContext.CancellationToken))
            {
                return;
            }
        }
    }
}
