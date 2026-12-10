using System;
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
public class WorkspaceSettingsController : TermoraiController, IWorkspaceSettingsAppService
{
    private readonly IWorkspaceSettingsAppService _workspaceSettingsAppService;

    public WorkspaceSettingsController(IWorkspaceSettingsAppService workspaceSettingsAppService)
    {
        _workspaceSettingsAppService = workspaceSettingsAppService;
    }

    [HttpGet("workspace-settings")]
    [Authorize(WorkspacePermissions.Default)]
    public async Task<WorkspaceSettingsDto> GetAsync(CancellationToken cancellationToken = default)
        => await _workspaceSettingsAppService.GetAsync(cancellationToken);

    [HttpPut("workspace-settings")]
    [Authorize(WorkspacePermissions.Manage)]
    public async Task<WorkspaceSettingsDto> UpdateAsync(WorkspaceSettingsUpdateDto input, CancellationToken cancellationToken = default)
        => await _workspaceSettingsAppService.UpdateAsync(input, cancellationToken);
}
