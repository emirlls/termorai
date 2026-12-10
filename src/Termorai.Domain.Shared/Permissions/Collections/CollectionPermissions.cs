using Termorai.Constants;

namespace Termorai.Permissions.Collections;

/// <summary>Contract collections. Reviewers and readers see only the collections they were added to.</summary>
public static class CollectionPermissions
{
    public const string GroupName = $"{TermoraiPermissions.Prefix}.Collections";

    /// <summary>See the collections the user may access.</summary>
    public const string Default = $"{GroupName}.{PermissionTypes.Default}";

    /// <summary>See every collection of the workspace without being added to it.</summary>
    public const string ViewAll = $"{GroupName}.{PermissionTypes.ViewAll}";

    /// <summary>Create, rename and archive collections.</summary>
    public const string Manage = $"{GroupName}.{PermissionTypes.Manage}";

    /// <summary>Add or remove collection members.</summary>
    public const string ManageAccess = $"{GroupName}.{PermissionTypes.ManageAccess}";
}
