using System;
using System.Collections.Generic;
using System.Linq;
using Termorai.Enums;
using Termorai.Permissions.Administration;
using Termorai.Permissions.Assistant;
using Termorai.Permissions.Audit;
using Termorai.Permissions.Collections;
using Termorai.Permissions.Documents;
using Termorai.Permissions.Extraction;
using Termorai.Permissions.Obligations;
using Termorai.Permissions.Platform;
using Termorai.Permissions.Reviews;
using Termorai.Permissions.Risks;
using Termorai.Permissions.Workspaces;
using Volo.Abp.Reflection;

namespace Termorai.Permissions;

/// <summary>
/// Platform-level permissions, one group per feature. Every registered user gets the member permissions through the
/// default role; workspace permissions are granted per tenant from the member's workspace role. Which records a user
/// may act on (tenant, collection membership) is still decided by the domain and repository rules.
/// </summary>
public static class TermoraiPermissions
{
    public const string Prefix = "Termorai";

    private static readonly Type[] FeaturePermissionTypes =
    [
        typeof(WorkspacePermissions),
        typeof(CollectionPermissions),
        typeof(DocumentPermissions),
        typeof(ExtractionPermissions),
        typeof(RiskPermissions),
        typeof(ObligationPermissions),
        typeof(AssistantPermissions),
        typeof(ReviewPermissions),
        typeof(AuditPermissions),
        typeof(AdministrationPermissions),
        typeof(PlatformPermissions)
    ];

    /// <summary>What every registered user needs before and outside a workspace: listing the own workspaces.</summary>
    private static readonly string[] MemberPermissions = [WorkspacePermissions.Default];

    private static readonly string[] ReaderPermissions =
    [
        WorkspacePermissions.Default,
        CollectionPermissions.Default,
        DocumentPermissions.Default, DocumentPermissions.Download,
        ExtractionPermissions.Default,
        RiskPermissions.Default,
        ObligationPermissions.Default,
        AssistantPermissions.Default
    ];

    private static readonly string[] ReviewerPermissions =
    [
        .. ReaderPermissions,
        ExtractionPermissions.Review,
        RiskPermissions.Review,
        ObligationPermissions.Complete, ObligationPermissions.Review,
        ReviewPermissions.Default, ReviewPermissions.Decide
    ];

    private static readonly string[] ContractManagerPermissions =
    [
        .. ReviewerPermissions.Where(permission => permission != ReviewPermissions.Decide),
        CollectionPermissions.ViewAll, CollectionPermissions.Manage, CollectionPermissions.ManageAccess,
        DocumentPermissions.Upload, DocumentPermissions.Archive,
        ObligationPermissions.Assign, ObligationPermissions.Manage,
        ReviewPermissions.Manage
    ];

    private static readonly string[] AuditorPermissions =
    [
        WorkspacePermissions.Default,
        CollectionPermissions.Default, CollectionPermissions.ViewAll,
        DocumentPermissions.Default, DocumentPermissions.Download,
        ExtractionPermissions.Default,
        RiskPermissions.Default,
        ObligationPermissions.Default,
        ReviewPermissions.Default,
        AuditPermissions.Default
    ];

    /// <summary>Reads like a reader where collections allow it; owns the obligations of the department's contracts.</summary>
    private static readonly string[] DepartmentManagerPermissions =
    [
        .. ReaderPermissions,
        ObligationPermissions.Complete, ObligationPermissions.Assign
    ];

    /// <summary>Only the obligations assigned to them: no contracts, findings or assistant.</summary>
    private static readonly string[] EmployeePermissions =
    [
        WorkspacePermissions.Default,
        ObligationPermissions.Default, ObligationPermissions.Complete
    ];

    private static readonly string[] TenantAdminPermissions =
    [
        .. ContractManagerPermissions,
        WorkspacePermissions.Invite, WorkspacePermissions.Manage,
        DocumentPermissions.Retry,
        RiskPermissions.ManageRules,
        ReviewPermissions.Decide,
        AuditPermissions.Default,
        AdministrationPermissions.Default
    ];

    public static IReadOnlyList<string> GetAll()
    {
        return FeaturePermissionTypes
            .SelectMany(ReflectionHelper.GetPublicConstantsRecursively)
            .Where(IsPermissionName)
            .ToList();
    }

    public static IReadOnlyList<string> GetMemberPermissions()
    {
        return MemberPermissions;
    }

    /// <summary>Every permission a workspace role can hold; revoked first when a member's role changes.</summary>
    public static IReadOnlyList<string> GetAllWorkspacePermissions()
    {
        return Enum.GetValues<WorkspaceRole>().SelectMany(GetWorkspaceRolePermissions).Distinct().ToList();
    }

    /// <summary>Permissions granted inside a workspace tenant for the member's role.</summary>
    public static IReadOnlyList<string> GetWorkspaceRolePermissions(WorkspaceRole role)
    {
        string[] permissions = role switch
        {
            WorkspaceRole.TenantAdmin => TenantAdminPermissions,
            WorkspaceRole.ContractManager => ContractManagerPermissions,
            WorkspaceRole.Reviewer => ReviewerPermissions,
            WorkspaceRole.Reader => ReaderPermissions,
            WorkspaceRole.Auditor => AuditorPermissions,
            WorkspaceRole.DepartmentManager => DepartmentManagerPermissions,
            WorkspaceRole.Employee => EmployeePermissions,
            _ => []
        };

        return permissions.Distinct().ToList();
    }

    /// <summary>Permission names are <c>Termorai.{Feature}.{Type}</c>; group names (<c>Termorai.{Feature}</c>) are skipped.</summary>
    private static bool IsPermissionName(string name) => name.Count(c => c == '.') == 2;
}
