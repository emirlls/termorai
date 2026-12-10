using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Entities.Documents;
using Volo.Abp.Domain.Repositories;

namespace Termorai.Repositories.Documents;

public interface IDocumentVersionRepository : IRepository<DocumentVersion, Guid>
{
    /// <summary>Versions of one document, newest first.</summary>
    Task<List<DocumentVersion>> GetListByDocumentAsync(Guid documentId, CancellationToken cancellationToken = default);

    Task<DocumentVersion?> FindByDocumentAsync(Guid documentId, Guid versionId, CancellationToken cancellationToken = default);

    Task<bool> ShaExistsAsync(Guid documentId, string sha256, CancellationToken cancellationToken = default);
}
