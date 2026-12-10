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

namespace Termorai.Repositories.Workspaces;

public class EfCoreWorkspaceSettingsRepository
    : EfCoreRepository<ITermoraiDbContext, WorkspaceSettings, Guid>, IWorkspaceSettingsRepository
{
    public EfCoreWorkspaceSettingsRepository(IDbContextProvider<ITermoraiDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<WorkspaceSettings?> FindCurrentAsync(CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync()).FirstOrDefaultAsync(GetCancellationToken(cancellationToken));
    }
}
