namespace Termorai.Dtos.Platform;

/// <summary>Creates a workspace tenant and invites its first administrator.</summary>
public record PlatformWorkspaceCreateDto(
    string Name,
    string AdminEmail,
    int? ValidityHours
);
