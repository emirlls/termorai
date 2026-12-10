using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus;
using Volo.Abp.Uow;

namespace Termorai.LiveUpdates;

/// <summary>
/// Tells the user's open connections once the result is committed, so a browser reloading on the event never reads
/// the old state.
/// </summary>
public class LiveEventPublisher : ILocalEventHandler<WorkFinishedEto>, ITransientDependency
{
    private readonly LiveEventHub _liveEventHub;
    private readonly IUnitOfWorkManager _unitOfWorkManager;

    public LiveEventPublisher(LiveEventHub liveEventHub, IUnitOfWorkManager unitOfWorkManager)
    {
        _liveEventHub = liveEventHub;
        _unitOfWorkManager = unitOfWorkManager;
    }

    public Task HandleEventAsync(WorkFinishedEto eventData)
    {
        var liveEvent = new LiveEventDto(
            eventData.Kind, eventData.SubjectId, eventData.Subject, eventData.Succeeded, eventData.FailureCode, eventData.TenantId);
        var unitOfWork = _unitOfWorkManager.Current;
        if (unitOfWork is null)
        {
            _liveEventHub.Publish(eventData.UserId, liveEvent);
            return Task.CompletedTask;
        }

        unitOfWork.OnCompleted(() =>
        {
            _liveEventHub.Publish(eventData.UserId, liveEvent);
            return Task.CompletedTask;
        });
        return Task.CompletedTask;
    }
}
