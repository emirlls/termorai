using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Termorai.Constants;
using Termorai.Dtos.Documents;
using Termorai.Dtos.Processing;
using Termorai.Permissions.Documents;
using Termorai.Services.Documents;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Content;

namespace Termorai.Controllers.Documents;

[Authorize(DocumentPermissions.Default)]
[RemoteService(Name = TermoraiRemoteServiceConsts.RemoteServiceName)]
[Area(TermoraiRemoteServiceConsts.ModuleName)]
[Route(TermoraiRemoteServiceConsts.RoutePrefix)]
public class ContractDocumentController : TermoraiController, IContractDocumentAppService
{
    private readonly IContractDocumentAppService _contractDocumentAppService;

    public ContractDocumentController(IContractDocumentAppService contractDocumentAppService)
    {
        _contractDocumentAppService = contractDocumentAppService;
    }

    /// <summary>Uploads a contract (PDF or DOCX) as multipart form field <c>file</c>; processing starts in the background.</summary>
    [HttpPost("documents")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(ContractDocumentConstants.RequestSizeLimitInBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = ContractDocumentConstants.RequestSizeLimitInBytes)]
    [Authorize(DocumentPermissions.Upload)]
    public async Task<ContractDocumentDetailDto> UploadAsync([FromForm] ContractDocumentUploadDto input, CancellationToken cancellationToken = default)
        => await _contractDocumentAppService.UploadAsync(input, cancellationToken);

    /// <summary>Uploads a new version of the document; earlier versions are kept.</summary>
    [HttpPost("documents/{id:guid}/versions")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(ContractDocumentConstants.RequestSizeLimitInBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = ContractDocumentConstants.RequestSizeLimitInBytes)]
    [Authorize(DocumentPermissions.Upload)]
    public async Task<ContractDocumentDetailDto> UploadVersionAsync(Guid id, [FromForm] DocumentVersionUploadDto input, CancellationToken cancellationToken = default)
        => await _contractDocumentAppService.UploadVersionAsync(id, input, cancellationToken);

    /// <summary>Documents of the collections the user may read.</summary>
    [HttpGet("documents")]
    public async Task<PagedResultDto<ContractDocumentDto>> GetListAsync([FromQuery] ContractDocumentListInput input, CancellationToken cancellationToken = default)
        => await _contractDocumentAppService.GetListAsync(input, cancellationToken);

    /// <summary>The document with its versions and the processing state of the current version.</summary>
    [HttpGet("documents/{id:guid}")]
    public async Task<ContractDocumentDetailDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
        => await _contractDocumentAppService.GetAsync(id, cancellationToken);

    /// <summary>Downloads the original file of a version.</summary>
    [HttpGet("documents/{id:guid}/versions/{versionId:guid}/file")]
    [Authorize(DocumentPermissions.Download)]
    public async Task<IRemoteStreamContent> GetFileAsync(Guid id, Guid versionId, CancellationToken cancellationToken = default)
        => await _contractDocumentAppService.GetFileAsync(id, versionId, cancellationToken);

    /// <summary>Extracted text of a version page by page, for the document viewer and citations.</summary>
    [HttpGet("documents/{id:guid}/versions/{versionId:guid}/pages")]
    public async Task<DocumentPagesDto> GetPagesAsync(Guid id, Guid versionId, CancellationToken cancellationToken = default)
        => await _contractDocumentAppService.GetPagesAsync(id, versionId, cancellationToken);

    /// <summary>Archives the document; it is deleted after the workspace's retention period.</summary>
    [HttpPost("documents/{id:guid}/archive")]
    [Authorize(DocumentPermissions.Archive)]
    public async Task ArchiveAsync(Guid id, CancellationToken cancellationToken = default)
        => await _contractDocumentAppService.ArchiveAsync(id, cancellationToken);

    /// <summary>Queues the failed stage of the current version again.</summary>
    [HttpPost("documents/{id:guid}/retry")]
    [Authorize(DocumentPermissions.Retry)]
    public async Task<ProcessingRunDto> RetryProcessingAsync(Guid id, CancellationToken cancellationToken = default)
        => await _contractDocumentAppService.RetryProcessingAsync(id, cancellationToken);
}
