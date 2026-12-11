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
using Volo.Abp.Content;
using Volo.Abp.Application.Dtos;

namespace Termorai.Controllers.Obligations;

[Authorize(ObligationPermissions.Default)]
[RemoteService(Name = TermoraiRemoteServiceConsts.RemoteServiceName)]
[Area(TermoraiRemoteServiceConsts.ModuleName)]
[Route(TermoraiRemoteServiceConsts.RoutePrefix)]
public class ObligationController : TermoraiController, IObligationAppService
{
    private readonly IObligationAppService _obligationAppService;

    public ObligationController(IObligationAppService obligationAppService)
    {
        _obligationAppService = obligationAppService;
    }

    /// <summary>Obligations across the documents the user may read, soonest first.</summary>
    [HttpGet("obligations")]
    public async Task<PagedResultDto<ObligationDto>> GetListAsync([FromQuery] ObligationListInput input, CancellationToken cancellationToken = default)
        => await _obligationAppService.GetListAsync(input, cancellationToken);

    [HttpGet("obligations/report")]
    public async Task<ObligationReportDto> GetReportAsync(CancellationToken cancellationToken = default)
        => await _obligationAppService.GetReportAsync(cancellationToken);

    [HttpGet("documents/{documentId:guid}/obligations")]
    public async Task<List<ObligationDto>> GetByDocumentAsync(Guid documentId, CancellationToken cancellationToken = default)
        => await _obligationAppService.GetByDocumentAsync(documentId, cancellationToken);

    [HttpPost("obligations")]
    [Authorize(ObligationPermissions.Manage)]
    public async Task<ObligationDto> CreateAsync(ObligationCreateDto input, CancellationToken cancellationToken = default)
        => await _obligationAppService.CreateAsync(input, cancellationToken);

    [HttpPut("obligations/{id:guid}")]
    [Authorize(ObligationPermissions.Manage)]
    public async Task<ObligationDto> UpdateAsync(Guid id, ObligationUpdateDto input, CancellationToken cancellationToken = default)
        => await _obligationAppService.UpdateAsync(id, input, cancellationToken);

    [HttpPut("obligations/{id:guid}/status")]
    [Authorize(ObligationPermissions.Complete)]
    public async Task<ObligationDto> UpdateStatusAsync(Guid id, ObligationStatusUpdateDto input, CancellationToken cancellationToken = default)
        => await _obligationAppService.UpdateStatusAsync(id, input, cancellationToken);

    [HttpPost("obligations/{id:guid}/change/accept")]
    [Authorize(ObligationPermissions.Manage)]
    public async Task<ObligationChangeResultDto> AcceptChangeAsync(Guid id, CancellationToken cancellationToken = default)
        => await _obligationAppService.AcceptChangeAsync(id, cancellationToken);

    [HttpPost("obligations/{id:guid}/change/decline")]
    [Authorize(ObligationPermissions.Manage)]
    public async Task<ObligationDto> DeclineChangeAsync(Guid id, CancellationToken cancellationToken = default)
        => await _obligationAppService.DeclineChangeAsync(id, cancellationToken);

    [HttpPut("obligations/{id:guid}/assignee")]
    [Authorize(ObligationPermissions.Assign)]
    public async Task<ObligationDto> AssignAsync(Guid id, ObligationAssignDto input, CancellationToken cancellationToken = default)
        => await _obligationAppService.AssignAsync(id, input, cancellationToken);

    [HttpDelete("obligations/{id:guid}")]
    [Authorize(ObligationPermissions.Manage)]
    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        => await _obligationAppService.DeleteAsync(id, cancellationToken);

    /// <summary>Attaches a file (PDF, DOCX, PNG or JPEG) as multipart form field <c>file</c>.</summary>
    [HttpPost("obligations/{id:guid}/evidence")]
    [Consumes("multipart/form-data")]
    [Authorize(ObligationPermissions.Complete)]
    public async Task<ObligationEvidenceDto> AddEvidenceAsync(Guid id, [FromForm] ObligationEvidenceUploadDto input, CancellationToken cancellationToken = default)
        => await _obligationAppService.AddEvidenceAsync(id, input, cancellationToken);

    [HttpGet("obligations/{id:guid}/evidence/{evidenceId:guid}/file")]
    public async Task<IRemoteStreamContent> GetEvidenceFileAsync(Guid id, Guid evidenceId, CancellationToken cancellationToken = default)
        => await _obligationAppService.GetEvidenceFileAsync(id, evidenceId, cancellationToken);

    [HttpDelete("obligations/{id:guid}/evidence/{evidenceId:guid}")]
    [Authorize(ObligationPermissions.Complete)]
    public async Task DeleteEvidenceAsync(Guid id, Guid evidenceId, CancellationToken cancellationToken = default)
        => await _obligationAppService.DeleteEvidenceAsync(id, evidenceId, cancellationToken);
}
