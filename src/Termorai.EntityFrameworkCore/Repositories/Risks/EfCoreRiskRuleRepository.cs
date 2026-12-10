using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Termorai.Entities.Risks;
using Termorai.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Termorai.Repositories.Risks;

public class EfCoreRiskRuleRepository
    : EfCoreRepository<ITermoraiDbContext, RiskRule, Guid>, IRiskRuleRepository
{
    public EfCoreRiskRuleRepository(IDbContextProvider<ITermoraiDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<List<RiskRule>> GetListOrderedAsync(bool onlyEnabled, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(r => !onlyEnabled || r.IsEnabled)
            .OrderBy(r => r.RuleType)
            .ThenBy(r => r.Name)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
