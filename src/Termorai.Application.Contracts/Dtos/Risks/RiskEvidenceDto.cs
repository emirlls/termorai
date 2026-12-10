using System;

namespace Termorai.Dtos.Risks;

public record RiskEvidenceDto(
    string? FieldKey,
    string? Value,
    string? Excerpt,
    int? PageNumber,
    Guid? ChunkId
);
