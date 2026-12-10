using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Termorai.Dtos.Audit;
using Termorai.Permissions.Audit;
using Termorai.Services.Audit;
using Volo.Abp;
using Volo.Abp.Application.Dtos;

namespace Termorai.Controllers.Audit;

[Authorize(AuditPermissions.Default)]
[RemoteService(Name = TermoraiRemoteServiceConsts.RemoteServiceName)]
[Area(TermoraiRemoteServiceConsts.ModuleName)]
[Route(TermoraiRemoteServiceConsts.RoutePrefix)]
public class AuditController : TermoraiController, IAuditAppService
{
    private readonly IAuditAppService _auditAppService;

    public AuditController(IAuditAppService auditAppService)
    {
        _auditAppService = auditAppService;
    }

    /// <summary>Who did what in the workspace, newest first.</summary>
    [HttpGet("audit-entries")]
    public async Task<PagedResultDto<AuditEntryDto>> GetListAsync([FromQuery] AuditEntryListInput input, CancellationToken cancellationToken = default)
        => await _auditAppService.GetListAsync(input, cancellationToken);
}
