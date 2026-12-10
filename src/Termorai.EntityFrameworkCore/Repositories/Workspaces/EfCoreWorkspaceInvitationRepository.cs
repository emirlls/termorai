using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Termorai.Entities.Workspaces;
using Termorai.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.MultiTenancy;

namespace Termorai.Repositories.Workspaces;

public class EfCoreWorkspaceInvitationRepository
    : EfCoreRepository<ITermoraiDbContext, WorkspaceInvitation, Guid>, IWorkspaceInvitationRepository
{
    public EfCoreWorkspaceInvitationRepository(IDbContextProvider<ITermoraiDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<WorkspaceInvitation?> FindByTokenHashAcrossTenantsAsync(string tokenHash, CancellationToken cancellationToken = default)
    {
        using (DataFilter.Disable<IMultiTenant>())
        {
            return await (await GetQueryableAsync())
                .FirstOrDefaultAsync(i => i.TokenHash == tokenHash, GetCancellationToken(cancellationToken));
        }
    }

    public async Task<List<WorkspaceInvitation>> GetPendingListAsync(DateTime now, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(i => i.AcceptedAt == null && !i.IsRevoked && i.ExpiresAt > now)
            .OrderByDescending(i => i.CreationTime)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
