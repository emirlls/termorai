using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Dtos.Obligations;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace Termorai.Services.Obligations;

/// <summary>The review center of AI-suggested obligations: nothing becomes an obligation without a person's approval.</summary>
public interface IObligationProposalAppService : IApplicationService
{
    Task<PagedResultDto<ObligationProposalDto>> GetListAsync(ObligationProposalListInput input, CancellationToken cancellationToken = default);

    Task<List<ObligationProposalDto>> GetByDocumentAsync(Guid documentId, CancellationToken cancellationToken = default);

    Task<ObligationProposalDto> UpdateAsync(Guid id, ObligationProposalUpdateDto input, CancellationToken cancellationToken = default);

    Task<ObligationProposalDto> FlagAsync(Guid id, ObligationProposalDecisionDto input, CancellationToken cancellationToken = default);

    Task<ObligationProposalDto> RejectAsync(Guid id, ObligationProposalDecisionDto input, CancellationToken cancellationToken = default);

    Task<ObligationDto> ApproveAsync(Guid id, ObligationProposalApproveDto input, CancellationToken cancellationToken = default);
}
