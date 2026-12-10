using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Entities.Workspaces;
using Volo.Abp.Domain.Repositories;

namespace Termorai.Repositories.Workspaces;

public interface IWorkspaceInvitationRepository : IRepository<WorkspaceInvitation, Guid>
{
    /// <summary>Looks the token up in every tenant; the caller switches to the invitation's tenant afterwards.</summary>
    Task<WorkspaceInvitation?> FindByTokenHashAcrossTenantsAsync(string tokenHash, CancellationToken cancellationToken = default);

    /// <summary>Invitations of the current workspace that can still be accepted, newest first.</summary>
    Task<List<WorkspaceInvitation>> GetPendingListAsync(DateTime now, CancellationToken cancellationToken = default);
}
