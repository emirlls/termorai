using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Entities.Obligations;
using Volo.Abp.Domain.Repositories;

namespace Termorai.Repositories.Obligations;

public interface IObligationEvidenceRepository : IRepository<ObligationEvidence, Guid>
{
    Task<List<ObligationEvidence>> GetListByObligationsAsync(IReadOnlyCollection<Guid> obligationIds, CancellationToken cancellationToken = default);

    Task<List<ObligationEvidence>> GetListByDocumentAsync(Guid documentId, CancellationToken cancellationToken = default);

    Task<int> GetCountAsync(Guid obligationId, CancellationToken cancellationToken = default);
}
