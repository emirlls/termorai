using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Dtos.Workspaces;
using Volo.Abp.Application.Services;

namespace Termorai.Services.Workspaces;

public interface IWorkspaceInvitationAppService : IApplicationService
{
    /// <summary>Invites a member into the current workspace.</summary>
    Task<WorkspaceInvitationDto> CreateAsync(WorkspaceInvitationCreateDto input, CancellationToken cancellationToken = default);

    Task<List<WorkspaceInvitationDto>> GetPendingListAsync(CancellationToken cancellationToken = default);

    Task<WorkspaceMembershipDto> AcceptAsync(WorkspaceInvitationAcceptDto input, CancellationToken cancellationToken = default);

    Task RevokeAsync(Guid id, CancellationToken cancellationToken = default);
}
