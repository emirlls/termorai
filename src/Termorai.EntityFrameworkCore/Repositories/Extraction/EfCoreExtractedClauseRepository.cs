using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Termorai.Entities.Extraction;
using Termorai.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Termorai.Repositories.Extraction;

public class EfCoreExtractedClauseRepository
    : EfCoreRepository<ITermoraiDbContext, ExtractedClause, Guid>, IExtractedClauseRepository
{
    public EfCoreExtractedClauseRepository(IDbContextProvider<ITermoraiDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<List<ExtractedClause>> GetListByVersionAsync(Guid documentVersionId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(c => c.DocumentVersionId == documentVersionId)
            .OrderBy(c => c.PageNumber)
            .ThenBy(c => c.ClauseType)
            .ToListAsync(GetCancellationToken(cancellationToken));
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
