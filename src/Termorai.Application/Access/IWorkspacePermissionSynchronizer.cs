using System;
using System.Threading.Tasks;
using Termorai.Enums;

namespace Termorai.Access;

/// <summary>
/// Keeps a member's permission grants in a workspace equal to the preset of their role: granting the role's
/// permissions and revoking every other workspace permission, so a role change never leaves old rights behind.
/// </summary>
public interface IWorkspacePermissionSynchronizer
{
    Task GrantRoleAsync(Guid tenantId, Guid userId, WorkspaceRole role);

    Task RevokeAllAsync(Guid tenantId, Guid userId);
}
