using System.Collections.Concurrent;
using System.Threading.Tasks;
using Termorai.LiveUpdates;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus;

namespace Termorai.LiveUpdates;

/// <summary>Keeps every finish event the processors publish, for assertions.</summary>
public class WorkFinishedRecorder : ILocalEventHandler<WorkFinishedEto>, ISingletonDependency
{
    public ConcurrentQueue<WorkFinishedEto> Events { get; } = new();

    public Task HandleEventAsync(WorkFinishedEto eventData)
    {
        Events.Enqueue(eventData);
        return Task.CompletedTask;
    }
}
