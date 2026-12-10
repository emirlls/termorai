using Termorai.Constants;

namespace Termorai.Permissions.Administration;

/// <summary>Workspace administration: processing queue, AI model profile and usage metrics.</summary>
public static class AdministrationPermissions
{
    public const string GroupName = $"{TermoraiPermissions.Prefix}.Administration";

    /// <summary>See processing health, the model profile and AI usage metrics.</summary>
    public const string Default = $"{GroupName}.{PermissionTypes.Default}";
}
