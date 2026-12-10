using Termorai.Entities.Processing;

namespace Termorai.Search;

public sealed record RankedChunk(DocumentChunk Chunk, SearchableVersion Version, double Score);
