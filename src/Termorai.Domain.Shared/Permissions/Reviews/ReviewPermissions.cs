using Termorai.Constants;

namespace Termorai.Permissions.Reviews;

/// <summary>Review and approval workflow.</summary>
public static class ReviewPermissions
{
    public const string GroupName = $"{TermoraiPermissions.Prefix}.Reviews";

    /// <summary>See review tasks.</summary>
    public const string Default = $"{GroupName}.{PermissionTypes.Default}";

    /// <summary>Create, assign, submit and archive review tasks.</summary>
    public const string Manage = $"{GroupName}.{PermissionTypes.Manage}";

    /// <summary>Approve, reject or request changes on review tasks assigned to the user.</summary>
    public const string Decide = $"{GroupName}.{PermissionTypes.Decide}";
}
