using System;

namespace Termorai.Dtos.Assistant;

public record CitationDto(
    string Label,
    Guid ChunkId,
    Guid DocumentId,
    Guid DocumentVersionId,
    string? DocumentTitle,
    int? PageNumber,
    string? SectionHeading,
    string Quote
);
