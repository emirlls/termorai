using System;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Dtos.Notifications;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Termorai.Services.Notifications;

/// <summary>The current user's notifications about finished AI work, from every company.</summary>
public interface INotificationAppService : IApplicationService
{
    /// <summary>Newest first, at most <c>NotificationConstants.MaxListCount</c>.</summary>
    Task<ListResultDto<NotificationDto>> GetListAsync(CancellationToken cancellationToken = default);

    Task<int> GetUnreadCountAsync(CancellationToken cancellationToken = default);

    Task MarkReadAsync(Guid id, CancellationToken cancellationToken = default);

    Task MarkAllReadAsync(CancellationToken cancellationToken = default);
}
