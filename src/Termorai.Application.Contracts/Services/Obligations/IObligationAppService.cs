using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Dtos.Obligations;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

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

    Task<ObligationDto> AssignAsync(Guid id, ObligationAssignDto input, CancellationToken cancellationToken = default);

    /// <summary>Deletes a manual obligation; derived ones follow the contract fields.</summary>
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
