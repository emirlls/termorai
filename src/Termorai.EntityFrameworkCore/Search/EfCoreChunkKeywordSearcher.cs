using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Termorai.EntityFrameworkCore;
using Termorai.Models.Search;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFrameworkCore;

namespace Termorai.Search;

/// <summary>
/// Provider-neutral keyword search: chunks containing the query terms, ranked by how many terms they contain.
/// The PostgreSQL host replaces it with full-text search; this form serves other providers and tests.
/// </summary>
public class EfCoreChunkKeywordSearcher : IChunkKeywordSearcher, ITransientDependency
{
    private readonly IDbContextProvider<ITermoraiDbContext> _dbContextProvider;

    public EfCoreChunkKeywordSearcher(IDbContextProvider<ITermoraiDbContext> dbContextProvider)
    {
        _dbContextProvider = dbContextProvider;
    }

    public async Task<List<ChunkSearchHit>> SearchAsync(
        string query,
        IReadOnlyCollection<Guid> documentVersionIds,
        int maxResultCount,
        CancellationToken cancellationToken = default
    )
    {
        var terms = KeywordQuery.Terms(query);
        if (terms.Count == 0 || documentVersionIds.Count == 0)
        {
            return [];
        }

        var dbContext = await _dbContextProvider.GetDbContextAsync();
        var candidates = await dbContext.DocumentChunks
            .Where(c => documentVersionIds.Contains(c.DocumentVersionId))
            .Select(c => new { c.Id, c.Text })
            .ToListAsync(cancellationToken);

        return candidates
            .Select(c => new ChunkSearchHit(c.Id, KeywordQuery.Score(c.Text, terms)))
            .Where(hit => hit.Score > 0)
            .OrderByDescending(hit => hit.Score)
            .ThenBy(hit => hit.ChunkId)
            .Take(maxResultCount)
            .ToList();
    }
}
