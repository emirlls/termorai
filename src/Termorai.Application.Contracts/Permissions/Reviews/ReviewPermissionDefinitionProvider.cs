using Volo.Abp.Authorization.Permissions;

namespace Termorai.Permissions.Reviews;

public class ReviewPermissionDefinitionProvider : TermoraiPermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        AddFeature(
            context,
            ReviewPermissions.GroupName,
            ReviewPermissions.Default,
            ReviewPermissions.Manage,
            ReviewPermissions.Decide
        );
    }
}
