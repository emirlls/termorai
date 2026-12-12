using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Entities.Workspaces;
using Volo.Abp.Domain.Repositories;

namespace Termorai.Repositories.Workspaces;

public interface IWorkspaceMembershipRepository : IRepository<WorkspaceMembership, Guid>
{
    /// <summary>The user's membership in the current workspace, active or not.</summary>
    Task<WorkspaceMembership?> FindByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Lists the active memberships of a user in every tenant.</summary>
    Task<List<WorkspaceMembership>> GetActiveListByUserIdAcrossTenantsAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Members of the current workspace, active first.</summary>
    Task<List<WorkspaceMembership>> GetMemberListAsync(bool includeInactive, CancellationToken cancellationToken = default);

    /// <summary>Counts the active administrators of a workspace, whatever the current tenant is.</summary>
    Task<int> GetActiveAdminCountAsync(Guid tenantId, CancellationToken cancellationToken = default);

    /// <summary>Which of the given users are active members of the current workspace.</summary>
    Task<List<Guid>> GetActiveUserIdsAsync(IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken = default);

    /// <summary>Every membership, active or not, of the given users in every workspace.</summary>
    Task<List<WorkspaceMembership>> GetListByUserIdsAcrossTenantsAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default);

    /// <summary>The number of active members of each given workspace; workspaces without members are left out.</summary>
    Task<Dictionary<Guid, int>> GetActiveCountsByTenantAcrossTenantsAsync(
        IReadOnlyCollection<Guid> tenantIds,
        CancellationToken cancellationToken = default);
}
