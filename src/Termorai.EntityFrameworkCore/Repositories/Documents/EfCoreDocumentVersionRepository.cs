using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Termorai.Entities.Documents;
using Termorai.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Termorai.Repositories.Documents;

public class EfCoreDocumentVersionRepository
    : EfCoreRepository<ITermoraiDbContext, DocumentVersion, Guid>, IDocumentVersionRepository
{
    public EfCoreDocumentVersionRepository(IDbContextProvider<ITermoraiDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<List<DocumentVersion>> GetListByDocumentAsync(Guid documentId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(v => v.DocumentId == documentId)
            .OrderByDescending(v => v.VersionNumber)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<DocumentVersion?> FindByDocumentAsync(Guid documentId, Guid versionId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .FirstOrDefaultAsync(v => v.Id == versionId && v.DocumentId == documentId, GetCancellationToken(cancellationToken));
    }

    public async Task<bool> ShaExistsAsync(Guid documentId, string sha256, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .AnyAsync(v => v.DocumentId == documentId && v.Sha256 == sha256, GetCancellationToken(cancellationToken));
    }
}
