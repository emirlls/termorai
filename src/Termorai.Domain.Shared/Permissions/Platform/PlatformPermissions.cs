using Termorai.Constants;

namespace Termorai.Permissions.Platform;

/// <summary>Platform administration across every workspace; granted on the host side only.</summary>
public static class PlatformPermissions
{
    public const string GroupName = $"{TermoraiPermissions.Prefix}.Platform";

    /// <summary>See every workspace.</summary>
    public const string Default = $"{GroupName}.{PermissionTypes.Default}";

    /// <summary>Create workspaces and invite their first administrator.</summary>
    public const string Manage = $"{GroupName}.{PermissionTypes.Manage}";
}
