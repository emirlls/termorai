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
public class WorkspaceMembershipController : TermoraiController, IWorkspaceMembershipAppService
{
    private readonly IWorkspaceMembershipAppService _workspaceMembershipAppService;

    public WorkspaceMembershipController(IWorkspaceMembershipAppService workspaceMembershipAppService)
    {
        _workspaceMembershipAppService = workspaceMembershipAppService;
    }

    /// <summary>Workspaces the current user is an active member of; the client picks one and sends it as the tenant.</summary>
    [HttpGet("workspaces/mine")]
    public async Task<List<WorkspaceMembershipDto>> GetMineAsync(CancellationToken cancellationToken = default)
        => await _workspaceMembershipAppService.GetMineAsync(cancellationToken);

    /// <summary>Members of the current workspace.</summary>
    [HttpGet("workspace-members")]
    [Authorize(WorkspacePermissions.Default)]
    public async Task<List<WorkspaceMemberDto>> GetMembersAsync([FromQuery] WorkspaceMemberListInput input, CancellationToken cancellationToken = default)
        => await _workspaceMembershipAppService.GetMembersAsync(input, cancellationToken);

    /// <summary>Changes a member's role; their permissions follow the role's preset.</summary>
    [HttpPut("workspace-members/{id:guid}/role")]
    [Authorize(WorkspacePermissions.Manage)]
    public async Task<WorkspaceMemberDto> ChangeRoleAsync(Guid id, WorkspaceMemberRoleUpdateDto input, CancellationToken cancellationToken = default)
        => await _workspaceMembershipAppService.ChangeRoleAsync(id, input, cancellationToken);

    /// <summary>Removes a member from the workspace; their access ends at once.</summary>
    [HttpDelete("workspace-members/{id:guid}")]
    [Authorize(WorkspacePermissions.Manage)]
    public async Task DeactivateAsync(Guid id, CancellationToken cancellationToken = default)
        => await _workspaceMembershipAppService.DeactivateAsync(id, cancellationToken);
}
