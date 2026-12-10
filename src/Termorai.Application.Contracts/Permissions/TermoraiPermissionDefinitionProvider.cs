using Termorai.Constants;
using Termorai.Localization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;

namespace Termorai.Permissions;

/// <summary>
/// Base of the per-feature providers: each feature is a permission group whose default permission
/// (view) is the parent of its action permissions, so actions cannot be granted without it.
/// </summary>
public abstract class TermoraiPermissionDefinitionProvider : PermissionDefinitionProvider
{
    protected static PermissionDefinition AddFeature(
        IPermissionDefinitionContext context,
        string groupName,
        string defaultPermission,
        params string[] actionPermissions
    )
    {
        var group = context.AddGroup(groupName, L(groupName));
        var root = group.AddPermission(defaultPermission, L(defaultPermission));

        foreach (var actionPermission in actionPermissions)
        {
            root.AddChild(actionPermission, L(actionPermission));
        }

        return root;
    }

    protected static LocalizableString L(string name)
    {
        return LocalizableString.Create<TermoraiResource>($"{LocalizationConstants.PermissionPrefix}{name}");
    }
}
