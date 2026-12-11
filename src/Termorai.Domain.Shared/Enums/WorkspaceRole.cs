namespace Termorai.Enums;

/// <summary>Role of a member inside a workspace (tenant). It only selects a permission preset; checks use permission names.</summary>
public enum WorkspaceRole
{
    TenantAdmin = 1,
    ContractManager = 2,
    Reviewer = 3,
    Reader = 4,
    Auditor = 5,

    /// <summary>Owns the obligations of the contracts assigned to their department and hands them out inside it.</summary>
    DepartmentManager = 6,

    /// <summary>Sees and completes the obligations assigned to them; no access to contracts by itself.</summary>
    Employee = 7
}
