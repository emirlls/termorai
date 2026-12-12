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
public class PlatformAuditController : TermoraiController, IPlatformAuditAppService
{
    private readonly IPlatformAuditAppService _platformAuditAppService;

    public PlatformAuditController(IPlatformAuditAppService platformAuditAppService)
    {
        _platformAuditAppService = platformAuditAppService;
    }

    /// <summary>The audit log of every workspace (host only).</summary>
    [HttpGet("platform/audit")]
    public async Task<PagedResultDto<PlatformAuditEntryDto>> GetListAsync([FromQuery] PlatformAuditEntryListInput input, CancellationToken cancellationToken = default)
        => await _platformAuditAppService.GetListAsync(input, cancellationToken);
}
