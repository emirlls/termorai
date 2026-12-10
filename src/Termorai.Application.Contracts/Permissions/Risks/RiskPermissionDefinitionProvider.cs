using Volo.Abp.Authorization.Permissions;

namespace Termorai.Permissions.Risks;

public class RiskPermissionDefinitionProvider : TermoraiPermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        AddFeature(
            context,
            RiskPermissions.GroupName,
            RiskPermissions.Default,
            RiskPermissions.Review,
            RiskPermissions.ManageRules
        );
    }
}
