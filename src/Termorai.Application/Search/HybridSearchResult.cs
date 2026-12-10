using System.Collections.Generic;

namespace Termorai.Search;

/// <param name="SemanticAvailable">False when the embedding model could not be used and only keyword results are given.</param>
public sealed record HybridSearchResult(IReadOnlyList<RankedChunk> Chunks, bool SemanticAvailable);
