using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Models.Search;

namespace Termorai.Search;

/// <summary>
/// Semantic half of the hybrid retrieval: nearest chunks by cosine similarity among the given versions, using only
/// vectors made by the given model and input version (vectors of different models are never compared).
/// </summary>
public interface IChunkVectorSearcher
{
    Task<List<ChunkSearchHit>> SearchAsync(
        float[] queryVector,
        string embeddingModel,
        string inputVersion,
        IReadOnlyCollection<Guid> documentVersionIds,
        int maxResultCount,
        CancellationToken cancellationToken = default);
}
