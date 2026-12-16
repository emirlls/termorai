namespace Termorai.Settings;

/// <summary>Platform-wide (global) settings, changed by the platform administrator.</summary>
public static class PlatformSettingNames
{
    private const string Prefix = "Termorai.Platform.";

    /// <summary>
    /// Whether a signed-in user without a workspace may create their own company workspace instead of waiting for an
    /// invitation. On by default (demo); when off, workspaces are opened by invitation only.
    /// </summary>
    public const string SelfServiceWorkspaces = Prefix + "SelfServiceWorkspaces";
}
