using Volo.Abp.Authorization.Permissions;

namespace Termorai.Permissions.Audit;

public class AuditPermissionDefinitionProvider : TermoraiPermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        AddFeature(
            context,
            AuditPermissions.GroupName,
            AuditPermissions.Default
        );
    }
}
