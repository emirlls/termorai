using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Termorai.Entities.Workspaces;
using Termorai.EntityFrameworkCore;
using Termorai.Enums;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.MultiTenancy;

namespace Termorai.Repositories.Workspaces;

public class EfCoreWorkspaceMembershipRepository
    : EfCoreRepository<ITermoraiDbContext, WorkspaceMembership, Guid>, IWorkspaceMembershipRepository
{
    public EfCoreWorkspaceMembershipRepository(IDbContextProvider<ITermoraiDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<WorkspaceMembership?> FindByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .FirstOrDefaultAsync(m => m.UserId == userId, GetCancellationToken(cancellationToken));
    }

    public async Task<List<WorkspaceMembership>> GetActiveListByUserIdAcrossTenantsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        using (DataFilter.Disable<IMultiTenant>())
        {
            return await (await GetQueryableAsync())
                .Where(m => m.UserId == userId && m.IsActive)
                .OrderBy(m => m.JoinedAt)
                .ToListAsync(GetCancellationToken(cancellationToken));
        }
    }

    public async Task<List<WorkspaceMembership>> GetMemberListAsync(bool includeInactive, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(m => includeInactive || m.IsActive)
            .OrderByDescending(m => m.IsActive)
            .ThenBy(m => m.JoinedAt)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<int> GetActiveAdminCountAsync(Guid tenantId, CancellationToken cancellationToken = default)
    {
        using (DataFilter.Disable<IMultiTenant>())
        {
            return await (await GetQueryableAsync())
                .CountAsync(m => m.TenantId == tenantId && m.IsActive && m.Role == WorkspaceRole.TenantAdmin, GetCancellationToken(cancellationToken));
        }
    }

    public async Task<List<Guid>> GetActiveUserIdsAsync(IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(m => m.IsActive && userIds.Contains(m.UserId))
            .Select(m => m.UserId)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<List<WorkspaceMembership>> GetListByUserIdsAcrossTenantsAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default
    )
    {
        using (DataFilter.Disable<IMultiTenant>())
        {
            return await (await GetQueryableAsync())
                .Where(m => userIds.Contains(m.UserId))
                .OrderBy(m => m.JoinedAt)
                .ToListAsync(GetCancellationToken(cancellationToken));
        }
    }

    public async Task<Dictionary<Guid, int>> GetActiveCountsByTenantAcrossTenantsAsync(
        IReadOnlyCollection<Guid> tenantIds,
        CancellationToken cancellationToken = default
    )
    {
        using (DataFilter.Disable<IMultiTenant>())
        {
            return await (await GetQueryableAsync())
                .Where(m => m.IsActive && m.TenantId != null && tenantIds.Contains(m.TenantId.Value))
                .GroupBy(m => m.TenantId!.Value)
                .Select(g => new { TenantId = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.TenantId, x => x.Count, GetCancellationToken(cancellationToken));
        }
    }
}
