using System;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Entities.Workspaces;
using Volo.Abp.Domain.Repositories;

namespace Termorai.Repositories.Workspaces;

public interface IWorkspaceSettingsRepository : IRepository<WorkspaceSettings, Guid>
{
    /// <summary>The settings row of the current workspace, or <c>null</c> when it still uses the defaults.</summary>
    Task<WorkspaceSettings?> FindCurrentAsync(CancellationToken cancellationToken = default);
}
