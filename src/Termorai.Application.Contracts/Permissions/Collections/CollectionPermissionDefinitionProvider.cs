using Volo.Abp.Authorization.Permissions;

namespace Termorai.Permissions.Collections;

public class CollectionPermissionDefinitionProvider : TermoraiPermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        AddFeature(
            context,
            CollectionPermissions.GroupName,
            CollectionPermissions.Default,
            CollectionPermissions.ViewAll,
            CollectionPermissions.Manage,
            CollectionPermissions.ManageAccess
        );
    }
}
