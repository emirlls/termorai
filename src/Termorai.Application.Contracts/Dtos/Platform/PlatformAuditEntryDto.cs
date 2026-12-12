using System;
using Termorai.Enums;

namespace Termorai.Dtos.Platform;

/// <summary>A workspace audit entry with the workspace and the actor named, for the platform administrator.</summary>
public record PlatformAuditEntryDto(
    Guid Id,
    Guid? WorkspaceId,
    string? WorkspaceName,
    Guid ActorUserId,
    string? ActorUserName,
    string? ActorEmail,
    AuditAction Action,
    Guid? DocumentId,
    Guid? TargetId,
    string? Details,
    DateTime OccurredAt
);
