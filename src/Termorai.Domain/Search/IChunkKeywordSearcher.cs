using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Termorai.Models.Search;

namespace Termorai.Search;

/// <summary>
/// Keyword half of the hybrid retrieval. Searches only the given versions, which the caller has resolved from the
/// user's authorized collection scope; there is no overload without that list.
/// </summary>
public interface IChunkKeywordSearcher
{
    Task<List<ChunkSearchHit>> SearchAsync(
        string query,
        IReadOnlyCollection<Guid> documentVersionIds,
        int maxResultCount,
        CancellationToken cancellationToken = default);
}
