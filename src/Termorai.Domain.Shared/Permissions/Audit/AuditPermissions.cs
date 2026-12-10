using Termorai.Constants;

namespace Termorai.Permissions.Audit;

/// <summary>Read-only audit trail of the workspace.</summary>
public static class AuditPermissions
{
    public const string GroupName = $"{TermoraiPermissions.Prefix}.Audit";

    /// <summary>Read audit events.</summary>
    public const string Default = $"{GroupName}.{PermissionTypes.Default}";
}
