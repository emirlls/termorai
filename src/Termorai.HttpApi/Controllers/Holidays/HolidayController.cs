using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Termorai.Dtos.Holidays;
using Termorai.Permissions.Workspaces;
using Termorai.Services.Holidays;
using Volo.Abp;

namespace Termorai.Controllers.Holidays;

[Authorize(WorkspacePermissions.Default)]
[RemoteService(Name = TermoraiRemoteServiceConsts.RemoteServiceName)]
[Area(TermoraiRemoteServiceConsts.ModuleName)]
[Route(TermoraiRemoteServiceConsts.RoutePrefix)]
public class HolidayController : TermoraiController, IHolidayAppService
{
    private readonly IHolidayAppService _holidayAppService;

    public HolidayController(IHolidayAppService holidayAppService)
    {
        _holidayAppService = holidayAppService;
    }

    [HttpGet("holidays")]
    public async Task<List<HolidayDto>> GetListAsync([FromQuery] int? year, CancellationToken cancellationToken = default)
        => await _holidayAppService.GetListAsync(year, cancellationToken);

    [HttpPost("holidays")]
    [Authorize(WorkspacePermissions.Manage)]
    public async Task<HolidayDto> CreateAsync(HolidayCreateDto input, CancellationToken cancellationToken = default)
        => await _holidayAppService.CreateAsync(input, cancellationToken);

    [HttpDelete("holidays/{id:guid}")]
    [Authorize(WorkspacePermissions.Manage)]
    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        => await _holidayAppService.DeleteAsync(id, cancellationToken);

    /// <summary>Adds Turkey's fixed-date public holidays of the year; religious holidays move and are added by hand.</summary>
    [HttpPost("holidays/national/{year:int}")]
    [Authorize(WorkspacePermissions.Manage)]
    public async Task<List<HolidayDto>> AddNationalAsync(int year, CancellationToken cancellationToken = default)
        => await _holidayAppService.AddNationalAsync(year, cancellationToken);
}
