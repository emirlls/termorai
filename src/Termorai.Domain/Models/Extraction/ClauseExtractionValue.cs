using Termorai.Enums;

namespace Termorai.Models.Extraction;

public sealed record ClauseExtractionValue(
    ClauseType ClauseType,
    string? Heading,
    string Excerpt,
    int? PageNumber,
    int? ChunkIndex,
    ExtractionQuality Quality);
