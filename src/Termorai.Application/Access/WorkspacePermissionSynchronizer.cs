using System;
using System.Linq;
using System.Threading.Tasks;
using Termorai.Enums;
using Termorai.Permissions;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using Volo.Abp.PermissionManagement;

namespace Termorai.Access;

/// <summary>Stores the grants with ABP permission management, as user grants inside the workspace (tenant).</summary>
public class WorkspacePermissionSynchronizer : IWorkspacePermissionSynchronizer, ITransientDependency
{
    private readonly IPermissionManager _permissionManager;
    private readonly ICurrentTenant _currentTenant;

    public WorkspacePermissionSynchronizer(IPermissionManager permissionManager, ICurrentTenant currentTenant)
    {
        _permissionManager = permissionManager;
        _currentTenant = currentTenant;
    }

    public async Task GrantRoleAsync(Guid tenantId, Guid userId, WorkspaceRole role)
    {
        var granted = TermoraiPermissions.GetWorkspaceRolePermissions(role).ToHashSet();
        await SetAsync(tenantId, userId, name => granted.Contains(name));
    }

    public async Task RevokeAllAsync(Guid tenantId, Guid userId)
    {
        await SetAsync(tenantId, userId, _ => false);
    }

    private async Task SetAsync(Guid tenantId, Guid userId, Func<string, bool> isGranted)
    {
        using (_currentTenant.Change(tenantId))
        {
            foreach (var permission in TermoraiPermissions.GetAllWorkspacePermissions())
            {
                await _permissionManager.SetAsync(permission, UserPermissionValueProvider.ProviderName, userId.ToString(), isGranted(permission));
            }
        }
    }
}
