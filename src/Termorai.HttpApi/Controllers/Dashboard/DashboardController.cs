using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Termorai.Dtos.Dashboard;
using Termorai.Permissions.Workspaces;
using Termorai.Services.Dashboard;
using Volo.Abp;

namespace Termorai.Controllers.Dashboard;

[Authorize(WorkspacePermissions.Default)]
[RemoteService(Name = TermoraiRemoteServiceConsts.RemoteServiceName)]
[Area(TermoraiRemoteServiceConsts.ModuleName)]
[Route(TermoraiRemoteServiceConsts.RoutePrefix)]
public class DashboardController : TermoraiController, IDashboardAppService
{
    private readonly IDashboardAppService _dashboardAppService;

    public DashboardController(IDashboardAppService dashboardAppService)
    {
        _dashboardAppService = dashboardAppService;
    }

    [HttpGet("dashboard")]
    public async Task<DashboardDto> GetAsync(CancellationToken cancellationToken = default)
        => await _dashboardAppService.GetAsync(cancellationToken);
}
