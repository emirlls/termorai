using System;

namespace Termorai.Dtos.Search;

/// <param name="Score">Relative rank within this response; not comparable between searches.</param>
public record SearchResultDto(
    Guid ChunkId,
    Guid DocumentId,
    Guid DocumentVersionId,
    string DocumentTitle,
    Guid CollectionId,
    int? PageNumber,
    string? SectionHeading,
    string Snippet,
    double Score
);
