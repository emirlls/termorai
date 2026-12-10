using Termorai.Constants;

namespace Termorai.Permissions.Risks;

/// <summary>Risk rules and findings.</summary>
public static class RiskPermissions
{
    public const string GroupName = $"{TermoraiPermissions.Prefix}.Risks";

    /// <summary>See risk findings.</summary>
    public const string Default = $"{GroupName}.{PermissionTypes.Default}";

    /// <summary>Accept, dismiss, resolve or assign findings.</summary>
    public const string Review = $"{GroupName}.{PermissionTypes.Review}";

    /// <summary>Configure the workspace risk rules.</summary>
    public const string ManageRules = $"{GroupName}.{PermissionTypes.ManageRules}";
}
