using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Entities.Extraction;
using Volo.Abp.Domain.Repositories;

namespace Termorai.Repositories.Extraction;

public interface IExtractedClauseRepository : IRepository<ExtractedClause, Guid>
{
    Task<List<ExtractedClause>> GetListByVersionAsync(Guid documentVersionId, CancellationToken cancellationToken = default);

    Task DeleteByVersionAsync(Guid documentVersionId, CancellationToken cancellationToken = default);

    Task DeleteByDocumentAsync(Guid documentId, CancellationToken cancellationToken = default);
}
