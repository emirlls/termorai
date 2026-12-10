using Termorai.Constants;

namespace Termorai.Permissions.Workspaces;

/// <summary>Membership of workspaces (tenants): the current user's workspaces, the members, invitations and settings.</summary>
public static class WorkspacePermissions
{
    public const string GroupName = $"{TermoraiPermissions.Prefix}.Workspaces";

    /// <summary>See the own workspaces and the members of the current one.</summary>
    public const string Default = $"{GroupName}.{PermissionTypes.Default}";

    /// <summary>Invite members into the current workspace.</summary>
    public const string Invite = $"{GroupName}.{PermissionTypes.Invite}";

    /// <summary>Change member roles, deactivate members and change workspace settings.</summary>
    public const string Manage = $"{GroupName}.{PermissionTypes.Manage}";
}
