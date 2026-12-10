using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Termorai.Dtos.Risks;
using Termorai.Permissions.Risks;
using Termorai.Services.Risks;
using Volo.Abp;
using Volo.Abp.Application.Dtos;

namespace Termorai.Controllers.Risks;

[Authorize(RiskPermissions.Default)]
[RemoteService(Name = TermoraiRemoteServiceConsts.RemoteServiceName)]
[Area(TermoraiRemoteServiceConsts.ModuleName)]
[Route(TermoraiRemoteServiceConsts.RoutePrefix)]
public class RiskFindingController : TermoraiController, IRiskFindingAppService
{
    private readonly IRiskFindingAppService _riskFindingAppService;

    public RiskFindingController(IRiskFindingAppService riskFindingAppService)
    {
        _riskFindingAppService = riskFindingAppService;
    }

    /// <summary>Findings across the documents the user may read.</summary>
    [HttpGet("risk-findings")]
    public async Task<PagedResultDto<RiskFindingDto>> GetListAsync([FromQuery] RiskFindingListInput input, CancellationToken cancellationToken = default)
        => await _riskFindingAppService.GetListAsync(input, cancellationToken);

    [HttpGet("documents/{documentId:guid}/risk-findings")]
    public async Task<List<RiskFindingDto>> GetByDocumentAsync(Guid documentId, [FromQuery] Guid? versionId, CancellationToken cancellationToken = default)
        => await _riskFindingAppService.GetByDocumentAsync(documentId, versionId, cancellationToken);

    [HttpPut("risk-findings/{id:guid}/status")]
    [Authorize(RiskPermissions.Review)]
    public async Task<RiskFindingDto> UpdateStatusAsync(Guid id, RiskFindingStatusUpdateDto input, CancellationToken cancellationToken = default)
        => await _riskFindingAppService.UpdateStatusAsync(id, input, cancellationToken);

    [HttpPut("risk-findings/{id:guid}/assignee")]
    [Authorize(RiskPermissions.Review)]
    public async Task<RiskFindingDto> AssignAsync(Guid id, RiskFindingAssignDto input, CancellationToken cancellationToken = default)
        => await _riskFindingAppService.AssignAsync(id, input, cancellationToken);
}
