using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Entities.Audit;
using Volo.Abp.Domain.Repositories;

namespace Termorai.Repositories.Audit;

public interface IAiUsageRecordRepository : IRepository<AiUsageRecord, Guid>
{
    /// <summary>Records of the current workspace since the given time.</summary>
    Task<List<AiUsageRecord>> GetListSinceAsync(DateTime since, CancellationToken cancellationToken = default);
}
