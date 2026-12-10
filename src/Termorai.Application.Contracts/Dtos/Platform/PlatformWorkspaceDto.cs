using System;

namespace Termorai.Dtos.Platform;

public record PlatformWorkspaceDto(
    Guid Id,
    string Name,
    DateTime CreationTime,
    int ActiveMembers
);
