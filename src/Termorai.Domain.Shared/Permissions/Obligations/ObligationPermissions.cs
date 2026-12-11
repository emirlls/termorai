using Termorai.Constants;

namespace Termorai.Permissions.Obligations;

/// <summary>Contract obligations: deadlines, who owns them and whether they were met.</summary>
public static class ObligationPermissions
{
    public const string GroupName = $"{TermoraiPermissions.Prefix}.Obligations";

    /// <summary>See obligations and their deadlines.</summary>
    public const string Default = $"{GroupName}.{PermissionTypes.Default}";

    /// <summary>Complete, dismiss or reopen an obligation.</summary>
    public const string Complete = $"{GroupName}.{PermissionTypes.Complete}";

    /// <summary>Choose who is responsible; without <see cref="Manage"/> only inside the own department.</summary>
    public const string Assign = $"{GroupName}.{PermissionTypes.Assign}";

    /// <summary>Create, edit, assign and delete obligations.</summary>
    public const string Manage = $"{GroupName}.{PermissionTypes.Manage}";
}
