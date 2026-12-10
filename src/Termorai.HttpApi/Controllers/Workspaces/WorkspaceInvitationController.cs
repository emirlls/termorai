using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Termorai.Dtos.Workspaces;
using Termorai.Permissions.Workspaces;
using Termorai.Services.Workspaces;
using Volo.Abp;

namespace Termorai.Controllers.Workspaces;

[Authorize]
[RemoteService(Name = TermoraiRemoteServiceConsts.RemoteServiceName)]
[Area(TermoraiRemoteServiceConsts.ModuleName)]
[Route(TermoraiRemoteServiceConsts.RoutePrefix)]
public class WorkspaceInvitationController : TermoraiController, IWorkspaceInvitationAppService
{
    private readonly IWorkspaceInvitationAppService _workspaceInvitationAppService;

    public WorkspaceInvitationController(IWorkspaceInvitationAppService workspaceInvitationAppService)
    {
        _workspaceInvitationAppService = workspaceInvitationAppService;
    }

    /// <summary>Invites a member into the current workspace. The token is returned only in this response.</summary>
    [HttpPost("workspace-invitations")]
    [Authorize(WorkspacePermissions.Invite)]
    public async Task<WorkspaceInvitationDto> CreateAsync(WorkspaceInvitationCreateDto input, CancellationToken cancellationToken = default)
        => await _workspaceInvitationAppService.CreateAsync(input, cancellationToken);

    /// <summary>Unused, unexpired invitations of the current workspace.</summary>
    [HttpGet("workspace-invitations")]
    [Authorize(WorkspacePermissions.Invite)]
    public async Task<List<WorkspaceInvitationDto>> GetPendingListAsync(CancellationToken cancellationToken = default)
        => await _workspaceInvitationAppService.GetPendingListAsync(cancellationToken);

    /// <summary>Joins the workspace of the invitation; needs a confirmed e-mail address matching the invitation.</summary>
    [HttpPost("workspace-invitations/accept")]
    public async Task<WorkspaceMembershipDto> AcceptAsync(WorkspaceInvitationAcceptDto input, CancellationToken cancellationToken = default)
        => await _workspaceInvitationAppService.AcceptAsync(input, cancellationToken);

    /// <summary>Revokes an unused invitation of the current workspace.</summary>
    [HttpDelete("workspace-invitations/{id:guid}")]
    [Authorize(WorkspacePermissions.Invite)]
    public async Task RevokeAsync(Guid id, CancellationToken cancellationToken = default)
        => await _workspaceInvitationAppService.RevokeAsync(id, cancellationToken);
}
