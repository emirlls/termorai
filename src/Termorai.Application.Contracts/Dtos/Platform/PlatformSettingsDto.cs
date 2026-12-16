namespace Termorai.Dtos.Platform;

/// <param name="SelfServiceWorkspaces">A signed-in user without a workspace may create their own company workspace.</param>
public record PlatformSettingsDto(bool SelfServiceWorkspaces);
