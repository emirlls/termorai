using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Entities.Extraction;
using Volo.Abp.Domain.Repositories;

namespace Termorai.Repositories.Extraction;

public interface IExtractedFieldRepository : IRepository<ExtractedField, Guid>
{
    Task<List<ExtractedField>> GetListByVersionAsync(Guid documentVersionId, CancellationToken cancellationToken = default);

    Task<List<ExtractedField>> GetListByVersionsAsync(IReadOnlyCollection<Guid> documentVersionIds, string fieldKey, CancellationToken cancellationToken = default);

    Task DeleteByDocumentAsync(Guid documentId, CancellationToken cancellationToken = default);
}
