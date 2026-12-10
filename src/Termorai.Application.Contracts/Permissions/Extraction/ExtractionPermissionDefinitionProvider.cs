using Volo.Abp.Authorization.Permissions;

namespace Termorai.Permissions.Extraction;

public class ExtractionPermissionDefinitionProvider : TermoraiPermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        AddFeature(
            context,
            ExtractionPermissions.GroupName,
            ExtractionPermissions.Default,
            ExtractionPermissions.Review
        );
    }
}
