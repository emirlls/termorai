using System;
using Termorai.Constants;
using Termorai.Enums;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;
using Volo.Abp.MultiTenancy;

namespace Termorai.Entities.Workspaces;

/// <summary>A global user's membership in one workspace tenant; a user can belong to several workspaces.</summary>
public class WorkspaceMembership : FullAuditedAggregateRoot<Guid>, IMultiTenant
{
    public Guid? TenantId { get; private set; }
    public Guid UserId { get; private set; }
    public WorkspaceRole Role { get; private set; }
    public DateTime JoinedAt { get; private set; }
    public bool IsActive { get; private set; }

    /// <summary>The member's department; a department manager manages this one.</summary>
    public Guid? DepartmentId { get; private set; }

    protected WorkspaceMembership()
    {
    }

    public WorkspaceMembership(Guid id, Guid tenantId, Guid userId, WorkspaceRole role, DateTime joinedAt) : base(id)
    {
        TenantId = Check.NotDefaultOrNull<Guid>(tenantId, nameof(tenantId));
        UserId = Check.NotDefaultOrNull<Guid>(userId, nameof(userId));
        Role = EnsureValidRole(role);
        JoinedAt = joinedAt;
        IsActive = true;
    }

    public void ChangeRole(WorkspaceRole role)
    {
        Role = EnsureValidRole(role);
    }

    public void SetDepartment(Guid? departmentId)
    {
        DepartmentId = departmentId;
    }

    public void Deactivate()
    {
        IsActive = false;
    }

    public void Reactivate(WorkspaceRole role)
    {
        if (IsActive)
        {
            throw new BusinessException(ExceptionCodes.Workspace.AlreadyActive);
        }

        Role = EnsureValidRole(role);
        IsActive = true;
    }

    internal static WorkspaceRole EnsureValidRole(WorkspaceRole role)
    {
        if (!Enum.IsDefined(role))
        {
            throw new BusinessException(ExceptionCodes.Workspace.InvalidRole)
                .WithData(ExceptionDataKeys.Parameter, nameof(role));
        }

        return role;
    }
}
