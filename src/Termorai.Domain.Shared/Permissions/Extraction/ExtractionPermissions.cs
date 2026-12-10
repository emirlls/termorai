using Termorai.Constants;

namespace Termorai.Permissions.Extraction;

/// <summary>Extracted contract fields and clauses.</summary>
public static class ExtractionPermissions
{
    public const string GroupName = $"{TermoraiPermissions.Prefix}.Extraction";

    /// <summary>See extracted fields and clauses with their evidence.</summary>
    public const string Default = $"{GroupName}.{PermissionTypes.Default}";

    /// <summary>Confirm, correct or reject extracted fields and mark version changes reviewed.</summary>
    public const string Review = $"{GroupName}.{PermissionTypes.Review}";
}
