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
/// Provider-neutral semantic search: cosine similarity computed in memory over the authorized versions' vectors.
/// The PostgreSQL host replaces it with a pgvector query that uses the HNSW index.
/// </summary>
public class EfCoreChunkVectorSearcher : IChunkVectorSearcher, ITransientDependency
{
    private readonly IDbContextProvider<ITermoraiDbContext> _dbContextProvider;

    public EfCoreChunkVectorSearcher(IDbContextProvider<ITermoraiDbContext> dbContextProvider)
    {
        _dbContextProvider = dbContextProvider;
    }

    public async Task<List<ChunkSearchHit>> SearchAsync(
        float[] queryVector,
        string embeddingModel,
        string inputVersion,
        IReadOnlyCollection<Guid> documentVersionIds,
        int maxResultCount,
        CancellationToken cancellationToken = default
    )
    {
        if (documentVersionIds.Count == 0)
        {
            return [];
        }

        var dbContext = await _dbContextProvider.GetDbContextAsync();
        var candidates = await dbContext.DocumentChunks
            .Where(c => documentVersionIds.Contains(c.DocumentVersionId)
                        && c.Embedding != null
                        && c.EmbeddingModel == embeddingModel
                        && c.EmbeddingInputVersion == inputVersion)
            .Select(c => new { c.Id, c.Embedding })
            .ToListAsync(cancellationToken);

        return candidates
            .Select(c => new ChunkSearchHit(c.Id, Cosine(queryVector, c.Embedding!)))
            .OrderByDescending(hit => hit.Score)
            .ThenBy(hit => hit.ChunkId)
            .Take(maxResultCount)
            .ToList();
    }

    private static double Cosine(float[] left, float[] right)
    {
        if (left.Length != right.Length)
        {
            return 0;
        }

        double dot = 0, leftNorm = 0, rightNorm = 0;
        for (var i = 0; i < left.Length; i++)
        {
            dot += left[i] * right[i];
            leftNorm += left[i] * left[i];
            rightNorm += right[i] * right[i];
        }

        return leftNorm == 0 || rightNorm == 0 ? 0 : dot / (Math.Sqrt(leftNorm) * Math.Sqrt(rightNorm));
    }
}
