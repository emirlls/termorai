using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Termorai.Dtos.Platform;
using Termorai.Permissions.Platform;
using Termorai.Services.Platform;
using Volo.Abp;
using Volo.Abp.Application.Dtos;

namespace Termorai.Controllers.Platform;

[Authorize(PlatformPermissions.Default)]
[RemoteService(Name = TermoraiRemoteServiceConsts.RemoteServiceName)]
[Area(TermoraiRemoteServiceConsts.ModuleName)]
[Route(TermoraiRemoteServiceConsts.RoutePrefix)]
public class PlatformWorkspaceController : TermoraiController, IPlatformWorkspaceAppService
{
    private readonly IPlatformWorkspaceAppService _platformWorkspaceAppService;

    public PlatformWorkspaceController(IPlatformWorkspaceAppService platformWorkspaceAppService)
    {
        _platformWorkspaceAppService = platformWorkspaceAppService;
    }

    /// <summary>Workspaces of the platform (host only).</summary>
    [HttpGet("platform/workspaces")]
    public async Task<PagedResultDto<PlatformWorkspaceDto>> GetListAsync([FromQuery] PlatformWorkspaceListInput input, CancellationToken cancellationToken = default)
        => await _platformWorkspaceAppService.GetListAsync(input, cancellationToken);

    /// <summary>Creates a workspace and invites its first administrator. The token is returned only in this response.</summary>
    [HttpPost("platform/workspaces")]
    [Authorize(PlatformPermissions.Manage)]
    public async Task<PlatformWorkspaceCreatedDto> CreateAsync(PlatformWorkspaceCreateDto input, CancellationToken cancellationToken = default)
        => await _platformWorkspaceAppService.CreateAsync(input, cancellationToken);
}
