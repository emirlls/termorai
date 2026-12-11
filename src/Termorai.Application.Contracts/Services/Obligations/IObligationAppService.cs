using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Dtos.Obligations;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Content;

namespace Termorai.Services.Obligations;

public interface IObligationAppService : IApplicationService
{
    /// <summary>Obligations of the documents the user may read, soonest first.</summary>
    Task<PagedResultDto<ObligationDto>> GetListAsync(ObligationListInput input, CancellationToken cancellationToken = default);

    /// <summary>Counts by department: open, overdue, due soon and completed.</summary>
    Task<ObligationReportDto> GetReportAsync(CancellationToken cancellationToken = default);

    Task<List<ObligationDto>> GetByDocumentAsync(Guid documentId, CancellationToken cancellationToken = default);

    Task<ObligationDto> CreateAsync(ObligationCreateDto input, CancellationToken cancellationToken = default);

    Task<ObligationDto> UpdateAsync(Guid id, ObligationUpdateDto input, CancellationToken cancellationToken = default);

    Task<ObligationDto> UpdateStatusAsync(Guid id, ObligationStatusUpdateDto input, CancellationToken cancellationToken = default);

    /// <summary>Carries out the change the contract fields call for: the new date, or removing the deadline.</summary>
    Task<ObligationChangeResultDto> AcceptChangeAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Keeps the current date; the same change is not asked again.</summary>
    Task<ObligationDto> DeclineChangeAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ObligationDto> AssignAsync(Guid id, ObligationAssignDto input, CancellationToken cancellationToken = default);

    /// <summary>Deletes a manual obligation; derived ones follow the contract fields.</summary>
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Attaches a file showing the obligation was met.</summary>
    Task<ObligationEvidenceDto> AddEvidenceAsync(Guid id, ObligationEvidenceUploadDto input, CancellationToken cancellationToken = default);

    Task<IRemoteStreamContent> GetEvidenceFileAsync(Guid id, Guid evidenceId, CancellationToken cancellationToken = default);

    /// <summary>The uploader or someone who manages obligations removes a file.</summary>
    Task DeleteEvidenceAsync(Guid id, Guid evidenceId, CancellationToken cancellationToken = default);
}
