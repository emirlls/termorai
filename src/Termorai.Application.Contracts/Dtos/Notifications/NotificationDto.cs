using System;
using Termorai.Enums;

namespace Termorai.Dtos.Notifications;

/// <param name="TenantId">The workspace whose page shows the result; null for personal work.</param>
public record NotificationDto(
    Guid Id,
    Guid? TenantId,
    LiveEventKind Kind,
    Guid SubjectId,
    string? Subject,
    bool Succeeded,
    string? FailureCode,
    bool IsRead,
    DateTime CreationTime
);
