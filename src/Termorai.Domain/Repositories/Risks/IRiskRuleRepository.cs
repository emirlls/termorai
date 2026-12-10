using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Entities.Risks;
using Volo.Abp.Domain.Repositories;

namespace Termorai.Repositories.Risks;

public interface IRiskRuleRepository : IRepository<RiskRule, Guid>
{
    /// <summary>Rules of the current workspace ordered by type.</summary>
    Task<List<RiskRule>> GetListOrderedAsync(bool onlyEnabled, CancellationToken cancellationToken = default);
}
