using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Termorai.Dtos.Platform;
using Termorai.Permissions.Platform;
using Termorai.Services.Platform;
using Volo.Abp;

namespace Termorai.Controllers.Platform;

[Authorize(PlatformPermissions.Default)]
[RemoteService(Name = TermoraiRemoteServiceConsts.RemoteServiceName)]
[Area(TermoraiRemoteServiceConsts.ModuleName)]
[Route(TermoraiRemoteServiceConsts.RoutePrefix)]
public class PlatformSettingController : TermoraiController, IPlatformSettingAppService
{
    private readonly IPlatformSettingAppService _platformSettingAppService;

    public PlatformSettingController(IPlatformSettingAppService platformSettingAppService)
    {
        _platformSettingAppService = platformSettingAppService;
    }

    /// <summary>The platform-wide settings (host only).</summary>
    [HttpGet("platform/settings")]
    public async Task<PlatformSettingsDto> GetAsync(CancellationToken cancellationToken = default)
        => await _platformSettingAppService.GetAsync(cancellationToken);

    /// <summary>Changes the platform-wide settings (host only).</summary>
    [HttpPut("platform/settings")]
    [Authorize(PlatformPermissions.Manage)]
    public async Task<PlatformSettingsDto> UpdateAsync(PlatformSettingsDto input, CancellationToken cancellationToken = default)
        => await _platformSettingAppService.UpdateAsync(input, cancellationToken);
}
