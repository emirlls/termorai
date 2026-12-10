using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Termorai.Enums;
using Termorai.Permissions;
using Volo.Abp.DependencyInjection;

namespace Termorai.Access;

/// <summary>
/// Workspace permission grants kept in memory instead of ABP's permission tables (host database). The test
/// permission checker reads them, so role presets are enforced exactly as granted.
/// </summary>
public class FakeWorkspacePermissionStore : IWorkspacePermissionSynchronizer, ISingletonDependency
{
    private readonly ConcurrentDictionary<(Guid TenantId, Guid UserId), HashSet<string>> _grants = new();

    public Task GrantRoleAsync(Guid tenantId, Guid userId, WorkspaceRole role)
    {
        _grants[(tenantId, userId)] = TermoraiPermissions.GetWorkspaceRolePermissions(role).ToHashSet();
        return Task.CompletedTask;
    }

    public Task RevokeAllAsync(Guid tenantId, Guid userId)
    {
        _grants[(tenantId, userId)] = [];
        return Task.CompletedTask;
    }

    /// <summary><c>null</c> when the user has no grants recorded in the workspace.</summary>
    public IReadOnlySet<string>? Find(Guid tenantId, Guid userId) => _grants.GetValueOrDefault((tenantId, userId));
}
