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
public class PlatformUserController : TermoraiController, IPlatformUserAppService
{
    private readonly IPlatformUserAppService _platformUserAppService;

    public PlatformUserController(IPlatformUserAppService platformUserAppService)
    {
        _platformUserAppService = platformUserAppService;
    }

    /// <summary>Every account of the platform with its workspaces (host only).</summary>
    [HttpGet("platform/users")]
    public async Task<PagedResultDto<PlatformUserDto>> GetListAsync([FromQuery] PlatformUserListInput input, CancellationToken cancellationToken = default)
        => await _platformUserAppService.GetListAsync(input, cancellationToken);
}
