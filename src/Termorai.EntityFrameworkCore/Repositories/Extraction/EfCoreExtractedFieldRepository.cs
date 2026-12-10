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

public class EfCoreExtractedFieldRepository
    : EfCoreRepository<ITermoraiDbContext, ExtractedField, Guid>, IExtractedFieldRepository
{
    public EfCoreExtractedFieldRepository(IDbContextProvider<ITermoraiDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<List<ExtractedField>> GetListByVersionAsync(Guid documentVersionId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(f => f.DocumentVersionId == documentVersionId)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<List<ExtractedField>> GetListByVersionsAsync(
        IReadOnlyCollection<Guid> documentVersionIds,
        string fieldKey,
        CancellationToken cancellationToken = default
    )
    {
        return await (await GetQueryableAsync())
            .Where(f => f.FieldKey == fieldKey && documentVersionIds.Contains(f.DocumentVersionId))
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task DeleteByDocumentAsync(Guid documentId, CancellationToken cancellationToken = default)
    {
        await DeleteDirectAsync(f => f.DocumentId == documentId, GetCancellationToken(cancellationToken));
    }
}
