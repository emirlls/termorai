using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Constants;
using Termorai.Dtos.Notifications;
using Termorai.Entities.Notifications;
using Termorai.Repositories.Notifications;
using Microsoft.AspNetCore.Authorization;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Users;

namespace Termorai.Services.Notifications;

[Authorize]
public class NotificationAppService : TermoraiAppService, INotificationAppService
{
    private readonly INotificationRepository _notificationRepository;

    public NotificationAppService(INotificationRepository notificationRepository)
    {
        _notificationRepository = notificationRepository;
    }

    public async Task<ListResultDto<NotificationDto>> GetListAsync(CancellationToken cancellationToken = default)
    {
        var notifications = await _notificationRepository.GetOwnedListAsync(CurrentUser.GetId(), NotificationConstants.MaxListCount, cancellationToken);
        return new ListResultDto<NotificationDto>(notifications.Select(ToDto).ToList());
    }

    public async Task<int> GetUnreadCountAsync(CancellationToken cancellationToken = default)
    {
        return await _notificationRepository.GetUnreadCountAsync(CurrentUser.GetId(), cancellationToken);
    }

    public async Task MarkReadAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var notification = await _notificationRepository.FindOwnedAsync(id, CurrentUser.GetId(), cancellationToken)
                           ?? throw new BusinessException(ExceptionCodes.Notification.NotFound);
        notification.MarkRead(Clock.Now);
        await _notificationRepository.UpdateAsync(notification, autoSave: true, cancellationToken);
    }

    public async Task MarkAllReadAsync(CancellationToken cancellationToken = default)
    {
        var unread = await _notificationRepository.GetUnreadOwnedListAsync(CurrentUser.GetId(), cancellationToken);
        foreach (var notification in unread)
        {
            notification.MarkRead(Clock.Now);
        }

        await _notificationRepository.UpdateManyAsync(unread, autoSave: true, cancellationToken);
    }

    private static NotificationDto ToDto(Notification notification) => new(
        notification.Id,
        notification.TenantId,
        notification.Kind,
        notification.SubjectId,
        notification.Subject,
        notification.Succeeded,
        notification.FailureCode,
        notification.IsRead,
        notification.CreationTime);
}
