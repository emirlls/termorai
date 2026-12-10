using Volo.Abp.Authorization.Permissions;

namespace Termorai.Permissions.Workspaces;

public class WorkspacePermissionDefinitionProvider : TermoraiPermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        AddFeature(
            context,
            WorkspacePermissions.GroupName,
            WorkspacePermissions.Default,
            WorkspacePermissions.Invite,
            WorkspacePermissions.Manage
        );
    }
}
