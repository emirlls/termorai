using Termorai.Constants;

namespace Termorai.Permissions.Documents;

/// <summary>Contract documents inside the collections the user may access.</summary>
public static class DocumentPermissions
{
    public const string GroupName = $"{TermoraiPermissions.Prefix}.Documents";

    /// <summary>See documents, versions, processing status and comparisons.</summary>
    public const string Default = $"{GroupName}.{PermissionTypes.Default}";

    /// <summary>Download original files.</summary>
    public const string Download = $"{GroupName}.{PermissionTypes.Download}";

    /// <summary>Upload documents and new versions.</summary>
    public const string Upload = $"{GroupName}.{PermissionTypes.Upload}";

    /// <summary>Archive documents.</summary>
    public const string Archive = $"{GroupName}.{PermissionTypes.Archive}";

    /// <summary>Retry failed processing.</summary>
    public const string Retry = $"{GroupName}.{PermissionTypes.Retry}";
}
