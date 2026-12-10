using System;

namespace Termorai.Models.Search;

/// <param name="Score">Relevance within one search half; only the rank order is used when the halves are fused.</param>
public sealed record ChunkSearchHit(Guid ChunkId, double Score);
