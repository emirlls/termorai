using System.Threading.Tasks;
using Termorai.Entities.Notifications;
using Termorai.Enums;
using Termorai.Repositories.Notifications;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus;
using Volo.Abp.Guids;

namespace Termorai.LiveUpdates;

/// <summary>
/// Keeps finished work in the user's notification list, in the unit of work that stores the result. Assistant
/// answers are left out: the user is on the conversation waiting for them.
/// </summary>
public class NotificationRecorder : ILocalEventHandler<WorkFinishedEto>, ITransientDependency
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IGuidGenerator _guidGenerator;

    public NotificationRecorder(INotificationRepository notificationRepository, IGuidGenerator guidGenerator)
    {
        _notificationRepository = notificationRepository;
        _guidGenerator = guidGenerator;
    }

    public async Task HandleEventAsync(WorkFinishedEto eventData)
    {
        if (eventData.Kind == LiveEventKind.AssistantAnswer)
        {
            return;
        }

        await _notificationRepository.InsertAsync(new Notification(
            _guidGenerator.Create(), eventData.TenantId, eventData.UserId, eventData.Kind, eventData.SubjectId, eventData.Subject,
            eventData.Succeeded, eventData.FailureCode), autoSave: true);
    }
}
