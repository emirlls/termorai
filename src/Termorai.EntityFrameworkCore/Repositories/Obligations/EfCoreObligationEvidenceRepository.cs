using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Termorai.Entities.Obligations;
using Termorai.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Termorai.Repositories.Obligations;

public class EfCoreObligationEvidenceRepository : EfCoreRepository<ITermoraiDbContext, ObligationEvidence, Guid>, IObligationEvidenceRepository
{
    public EfCoreObligationEvidenceRepository(IDbContextProvider<ITermoraiDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<List<ObligationEvidence>> GetListByObligationsAsync(IReadOnlyCollection<Guid> obligationIds, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(e => obligationIds.Contains(e.ObligationId))
            .OrderBy(e => e.CreationTime)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<List<ObligationEvidence>> GetListByDocumentAsync(Guid documentId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync()).Where(e => e.DocumentId == documentId).ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<int> GetCountAsync(Guid obligationId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync()).CountAsync(e => e.ObligationId == obligationId, GetCancellationToken(cancellationToken));
    }
}
