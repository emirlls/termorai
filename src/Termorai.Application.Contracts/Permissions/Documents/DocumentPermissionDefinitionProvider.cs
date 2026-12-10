using Volo.Abp.Authorization.Permissions;

namespace Termorai.Permissions.Documents;

public class DocumentPermissionDefinitionProvider : TermoraiPermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        AddFeature(
            context,
            DocumentPermissions.GroupName,
            DocumentPermissions.Default,
            DocumentPermissions.Download,
            DocumentPermissions.Upload,
            DocumentPermissions.Archive,
            DocumentPermissions.Retry
        );
    }
}
