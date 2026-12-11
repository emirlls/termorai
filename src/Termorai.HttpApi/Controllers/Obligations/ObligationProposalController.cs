using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Termorai.Dtos.Obligations;
using Termorai.Permissions.Obligations;
using Termorai.Services.Obligations;
using Volo.Abp;
using Volo.Abp.Application.Dtos;

namespace Termorai.Controllers.Obligations;

[Authorize(ObligationPermissions.Review)]
[RemoteService(Name = TermoraiRemoteServiceConsts.RemoteServiceName)]
[Area(TermoraiRemoteServiceConsts.ModuleName)]
[Route(TermoraiRemoteServiceConsts.RoutePrefix)]
public class ObligationProposalController : TermoraiController, IObligationProposalAppService
{
    private readonly IObligationProposalAppService _proposalAppService;

    public ObligationProposalController(IObligationProposalAppService proposalAppService)
    {
        _proposalAppService = proposalAppService;
    }

    [HttpGet("obligation-proposals")]
    public async Task<PagedResultDto<ObligationProposalDto>> GetListAsync([FromQuery] ObligationProposalListInput input,
        CancellationToken cancellationToken = default)
        => await _proposalAppService.GetListAsync(input, cancellationToken);

    [HttpGet("documents/{documentId:guid}/obligation-proposals")]
    public async Task<List<ObligationProposalDto>> GetByDocumentAsync(Guid documentId, CancellationToken cancellationToken = default)
        => await _proposalAppService.GetByDocumentAsync(documentId, cancellationToken);

    [HttpPut("obligation-proposals/{id:guid}")]
    public async Task<ObligationProposalDto> UpdateAsync(Guid id, ObligationProposalUpdateDto input, CancellationToken cancellationToken = default)
        => await _proposalAppService.UpdateAsync(id, input, cancellationToken);

    [HttpPost("obligation-proposals/{id:guid}/flag")]
    public async Task<ObligationProposalDto> FlagAsync(Guid id, ObligationProposalDecisionDto input, CancellationToken cancellationToken = default)
        => await _proposalAppService.FlagAsync(id, input, cancellationToken);

    [HttpPost("obligation-proposals/{id:guid}/reject")]
    public async Task<ObligationProposalDto> RejectAsync(Guid id, ObligationProposalDecisionDto input, CancellationToken cancellationToken = default)
        => await _proposalAppService.RejectAsync(id, input, cancellationToken);

    [HttpPost("obligation-proposals/{id:guid}/approve")]
    [Authorize(ObligationPermissions.Manage)]
    public async Task<ObligationDto> ApproveAsync(Guid id, ObligationProposalApproveDto input, CancellationToken cancellationToken = default)
        => await _proposalAppService.ApproveAsync(id, input, cancellationToken);
}
