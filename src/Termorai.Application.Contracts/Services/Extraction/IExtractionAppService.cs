using System;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Dtos.Extraction;
using Volo.Abp.Application.Services;

namespace Termorai.Services.Extraction;

public interface IExtractionAppService : IApplicationService
{
    /// <summary>Fields and clauses of a version; the current version when <paramref name="versionId"/> is null.</summary>
    Task<DocumentExtractionDto> GetAsync(Guid documentId, Guid? versionId, CancellationToken cancellationToken = default);

    /// <summary>Confirms, corrects or rejects a field; risk rules are evaluated again with the human value.</summary>
    Task<ExtractedFieldDto> ReviewFieldAsync(Guid fieldId, FieldReviewDto input, CancellationToken cancellationToken = default);
}
