using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Termorai.Dtos.Workspaces;
using Termorai.Services.Workspaces;
using Volo.Abp;

namespace Termorai.Controllers.Workspaces;

[Authorize]
[RemoteService(Name = TermoraiRemoteServiceConsts.RemoteServiceName)]
[Area(TermoraiRemoteServiceConsts.ModuleName)]
[Route(TermoraiRemoteServiceConsts.RoutePrefix)]
public class WorkspaceOnboardingController : TermoraiController, IWorkspaceOnboardingAppService
{
    private readonly IWorkspaceOnboardingAppService _workspaceOnboardingAppService;

    public WorkspaceOnboardingController(IWorkspaceOnboardingAppService workspaceOnboardingAppService)
    {
        _workspaceOnboardingAppService = workspaceOnboardingAppService;
    }

    /// <summary>Whether the signed-in user may open their own workspace without an invitation.</summary>
    [HttpGet("workspaces/onboarding")]
    public async Task<WorkspaceOnboardingDto> GetAsync(CancellationToken cancellationToken = default)
        => await _workspaceOnboardingAppService.GetAsync(cancellationToken);

    /// <summary>Creates the user's company workspace and makes them its administrator.</summary>
    [HttpPost("workspaces/onboarding")]
    public async Task<WorkspaceMembershipDto> CreateWorkspaceAsync(WorkspaceSelfServiceCreateDto input, CancellationToken cancellationToken = default)
        => await _workspaceOnboardingAppService.CreateWorkspaceAsync(input, cancellationToken);
}
