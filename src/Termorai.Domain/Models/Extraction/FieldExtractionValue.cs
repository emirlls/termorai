using Termorai.Enums;

namespace Termorai.Models.Extraction;

/// <summary>One field as the model returned it; <see cref="ChunkIndex"/> points at the chunk the evidence came from.</summary>
public sealed record FieldExtractionValue(
    string Key,
    string? Value,
    string? Evidence,
    int? PageNumber,
    int? ChunkIndex,
    ExtractionQuality? Quality);
