using Volo.Abp.Authorization.Permissions;

namespace Termorai.Permissions.Obligations;

public class ObligationPermissionDefinitionProvider : TermoraiPermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        AddFeature(
            context,
            ObligationPermissions.GroupName,
            ObligationPermissions.Default,
            ObligationPermissions.Complete,
            ObligationPermissions.Assign,
            ObligationPermissions.Review,
            ObligationPermissions.Manage
        );
    }
}
