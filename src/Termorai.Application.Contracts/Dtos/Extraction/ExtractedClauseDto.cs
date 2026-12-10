using System;
using Termorai.Enums;

namespace Termorai.Dtos.Extraction;

public record ExtractedClauseDto(
    Guid Id,
    ClauseType ClauseType,
    string? Heading,
    string Excerpt,
    int? PageNumber,
    Guid? ChunkId,
    ExtractionQuality Quality
);
