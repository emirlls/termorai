using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Termorai.Entities.Processing;
using Termorai.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Termorai.Repositories.Processing;

public class EfCoreDocumentChunkRepository
    : EfCoreRepository<ITermoraiDbContext, DocumentChunk, Guid>, IDocumentChunkRepository
{
    public EfCoreDocumentChunkRepository(IDbContextProvider<ITermoraiDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<List<DocumentChunk>> GetListByVersionAsync(Guid documentVersionId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(c => c.DocumentVersionId == documentVersionId)
            .OrderBy(c => c.ChunkIndex)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<List<DocumentChunk>> GetListByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(c => ids.Contains(c.Id))
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<int> CountByVersionAsync(Guid documentVersionId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync()).CountAsync(c => c.DocumentVersionId == documentVersionId, GetCancellationToken(cancellationToken));
    }

    public async Task DeleteByVersionAsync(Guid documentVersionId, CancellationToken cancellationToken = default)
    {
        await DeleteDirectAsync(c => c.DocumentVersionId == documentVersionId, GetCancellationToken(cancellationToken));
    }

    public async Task DeleteByDocumentAsync(Guid documentId, CancellationToken cancellationToken = default)
    {
        await DeleteDirectAsync(c => c.DocumentId == documentId, GetCancellationToken(cancellationToken));
    }
}
