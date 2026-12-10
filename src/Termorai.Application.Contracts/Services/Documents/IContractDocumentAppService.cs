using System;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Dtos.Documents;
using Termorai.Dtos.Processing;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Content;

namespace Termorai.Services.Documents;

public interface IContractDocumentAppService : IApplicationService
{
    /// <summary>Stores the file, creates version 1 and queues it for processing.</summary>
    Task<ContractDocumentDetailDto> UploadAsync(ContractDocumentUploadDto input, CancellationToken cancellationToken = default);

    /// <summary>Adds a new version and queues it; earlier versions and their analysis stay.</summary>
    Task<ContractDocumentDetailDto> UploadVersionAsync(Guid id, DocumentVersionUploadDto input, CancellationToken cancellationToken = default);

    Task<PagedResultDto<ContractDocumentDto>> GetListAsync(ContractDocumentListInput input, CancellationToken cancellationToken = default);

    Task<ContractDocumentDetailDto> GetAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IRemoteStreamContent> GetFileAsync(Guid id, Guid versionId, CancellationToken cancellationToken = default);

    /// <summary>The extracted text of a version page by page, for the evidence viewer.</summary>
    Task<DocumentPagesDto> GetPagesAsync(Guid id, Guid versionId, CancellationToken cancellationToken = default);

    Task ArchiveAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Queues failed processing of the current version again from the failed stage.</summary>
    Task<ProcessingRunDto> RetryProcessingAsync(Guid id, CancellationToken cancellationToken = default);
}
