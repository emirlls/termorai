using Volo.Abp.Authorization.Permissions;

namespace Termorai.Permissions.Administration;

public class AdministrationPermissionDefinitionProvider : TermoraiPermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        AddFeature(
            context,
            AdministrationPermissions.GroupName,
            AdministrationPermissions.Default
        );
    }
}
