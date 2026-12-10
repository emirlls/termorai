using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Entities.Processing;
using Volo.Abp.Domain.Repositories;

namespace Termorai.Repositories.Processing;

public interface IDocumentChunkRepository : IRepository<DocumentChunk, Guid>
{
    /// <summary>Chunks of one version in reading order.</summary>
    Task<List<DocumentChunk>> GetListByVersionAsync(Guid documentVersionId, CancellationToken cancellationToken = default);

    Task<List<DocumentChunk>> GetListByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);

    Task<int> CountByVersionAsync(Guid documentVersionId, CancellationToken cancellationToken = default);

    /// <summary>Replaces the chunks of a version (text extraction is retried idempotently).</summary>
    Task DeleteByVersionAsync(Guid documentVersionId, CancellationToken cancellationToken = default);

    Task DeleteByDocumentAsync(Guid documentId, CancellationToken cancellationToken = default);
}
