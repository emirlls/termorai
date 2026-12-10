using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Termorai.Dtos.Comparisons;
using Termorai.Permissions.Documents;
using Termorai.Permissions.Reviews;
using Termorai.Services.Comparisons;
using Volo.Abp;

namespace Termorai.Controllers.Comparisons;

[Authorize(DocumentPermissions.Default)]
[RemoteService(Name = TermoraiRemoteServiceConsts.RemoteServiceName)]
[Area(TermoraiRemoteServiceConsts.ModuleName)]
[Route(TermoraiRemoteServiceConsts.RoutePrefix)]
public class VersionComparisonController : TermoraiController, IVersionComparisonAppService
{
    private readonly IVersionComparisonAppService _versionComparisonAppService;

    public VersionComparisonController(IVersionComparisonAppService versionComparisonAppService)
    {
        _versionComparisonAppService = versionComparisonAppService;
    }

    /// <summary>Section, field and finding differences between two versions of the document.</summary>
    [HttpGet("documents/{documentId:guid}/comparison")]
    public async Task<VersionComparisonDto> CompareAsync(Guid documentId, [FromQuery] VersionComparisonInput input, CancellationToken cancellationToken = default)
        => await _versionComparisonAppService.CompareAsync(documentId, input, cancellationToken);

    /// <summary>Marks one change of a comparison as reviewed.</summary>
    [HttpPost("documents/{documentId:guid}/comparison/reviews")]
    [Authorize(ReviewPermissions.Default)]
    public async Task MarkReviewedAsync(Guid documentId, ChangeReviewCreateDto input, CancellationToken cancellationToken = default)
        => await _versionComparisonAppService.MarkReviewedAsync(documentId, input, cancellationToken);
}
