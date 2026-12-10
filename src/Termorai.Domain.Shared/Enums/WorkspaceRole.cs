namespace Termorai.Enums;

/// <summary>Role of a member inside a workspace (tenant). It only selects a permission preset; checks use permission names.</summary>
public enum WorkspaceRole
{
    TenantAdmin = 1,
    ContractManager = 2,
    Reviewer = 3,
    Reader = 4,
    Auditor = 5
}
