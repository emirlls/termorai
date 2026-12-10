using Termorai.Constants;

namespace Termorai.Permissions.Assistant;

/// <summary>Search and the evidence-based assistant over the documents the user may access.</summary>
public static class AssistantPermissions
{
    public const string GroupName = $"{TermoraiPermissions.Prefix}.Assistant";

    /// <summary>Search documents and ask the assistant.</summary>
    public const string Default = $"{GroupName}.{PermissionTypes.Default}";
}
