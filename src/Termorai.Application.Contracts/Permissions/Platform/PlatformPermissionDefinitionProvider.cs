using Volo.Abp.Authorization.Permissions;

namespace Termorai.Permissions.Platform;

public class PlatformPermissionDefinitionProvider : TermoraiPermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        AddFeature(
            context,
            PlatformPermissions.GroupName,
            PlatformPermissions.Default,
            PlatformPermissions.Manage
        );
    }
}
