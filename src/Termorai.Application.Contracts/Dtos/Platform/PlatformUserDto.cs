using System;
using System.Collections.Generic;
using Termorai.Enums;

namespace Termorai.Dtos.Platform;

/// <summary>An account of the platform with the workspaces it belongs to; for the platform administrator only.</summary>
public record PlatformUserDto(
    Guid Id,
    string UserName,
    string? Email,
    string? FullName,
    bool EmailConfirmed,
    bool IsActive,
    bool IsLockedOut,
    DateTime CreationTime,
    IReadOnlyList<PlatformUserWorkspaceDto> Workspaces
);

/// <param name="IsActive">False once the member was deactivated in that workspace.</param>
public record PlatformUserWorkspaceDto(
    Guid WorkspaceId,
    string WorkspaceName,
    WorkspaceRole Role,
    bool IsActive
);
