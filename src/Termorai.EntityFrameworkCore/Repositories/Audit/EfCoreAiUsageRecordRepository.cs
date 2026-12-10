using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Termorai.Entities.Audit;
using Termorai.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Termorai.Repositories.Audit;

public class EfCoreAiUsageRecordRepository
    : EfCoreRepository<ITermoraiDbContext, AiUsageRecord, Guid>, IAiUsageRecordRepository
{
    public EfCoreAiUsageRecordRepository(IDbContextProvider<ITermoraiDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<List<AiUsageRecord>> GetListSinceAsync(DateTime since, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(r => r.OccurredAt >= since)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }
}
