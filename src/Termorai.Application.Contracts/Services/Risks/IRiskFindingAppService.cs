using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Dtos.Risks;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Termorai.Services.Risks;

public interface IRiskFindingAppService : IApplicationService
{
    Task<PagedResultDto<RiskFindingDto>> GetListAsync(RiskFindingListInput input, CancellationToken cancellationToken = default);

    /// <summary>Findings of a version; the current version when <paramref name="versionId"/> is null.</summary>
    Task<List<RiskFindingDto>> GetByDocumentAsync(Guid documentId, Guid? versionId, CancellationToken cancellationToken = default);

    Task<RiskFindingDto> UpdateStatusAsync(Guid id, RiskFindingStatusUpdateDto input, CancellationToken cancellationToken = default);

    Task<RiskFindingDto> AssignAsync(Guid id, RiskFindingAssignDto input, CancellationToken cancellationToken = default);
}
