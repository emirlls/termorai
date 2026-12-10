using Volo.Abp.Authorization.Permissions;

namespace Termorai.Permissions.Assistant;

public class AssistantPermissionDefinitionProvider : TermoraiPermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        AddFeature(
            context,
            AssistantPermissions.GroupName,
            AssistantPermissions.Default
        );
    }
}
