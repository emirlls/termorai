using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Dtos.Risks;
using Volo.Abp.Application.Services;

namespace Termorai.Services.Risks;

public interface IRiskRuleAppService : IApplicationService
{
    Task<List<RiskRuleDto>> GetListAsync(CancellationToken cancellationToken = default);

    /// <summary>Changes a rule; its version increases and later evaluations record the new version.</summary>
    Task<RiskRuleDto> UpdateAsync(Guid id, RiskRuleUpdateDto input, CancellationToken cancellationToken = default);
}
