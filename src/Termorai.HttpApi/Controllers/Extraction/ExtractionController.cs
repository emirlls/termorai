using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Termorai.Dtos.Extraction;
using Termorai.Permissions.Extraction;
using Termorai.Services.Extraction;
using Volo.Abp;

namespace Termorai.Controllers.Extraction;

[Authorize(ExtractionPermissions.Default)]
[RemoteService(Name = TermoraiRemoteServiceConsts.RemoteServiceName)]
[Area(TermoraiRemoteServiceConsts.ModuleName)]
[Route(TermoraiRemoteServiceConsts.RoutePrefix)]
public class ExtractionController : TermoraiController, IExtractionAppService
{
    private readonly IExtractionAppService _extractionAppService;

    public ExtractionController(IExtractionAppService extractionAppService)
    {
        _extractionAppService = extractionAppService;
    }

    /// <summary>Extracted fields and clauses of a version (the current one when none is given), with their evidence.</summary>
    [HttpGet("documents/{documentId:guid}/extraction")]
    public async Task<DocumentExtractionDto> GetAsync(Guid documentId, [FromQuery] Guid? versionId, CancellationToken cancellationToken = default)
        => await _extractionAppService.GetAsync(documentId, versionId, cancellationToken);

    /// <summary>Confirms, corrects or rejects an extracted value; the risk rules run again with the decision.</summary>
    [HttpPost("extracted-fields/{fieldId:guid}/review")]
    [Authorize(ExtractionPermissions.Review)]
    public async Task<ExtractedFieldDto> ReviewFieldAsync(Guid fieldId, FieldReviewDto input, CancellationToken cancellationToken = default)
        => await _extractionAppService.ReviewFieldAsync(fieldId, input, cancellationToken);
}
