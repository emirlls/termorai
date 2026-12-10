using System;
using Termorai.Enums;

namespace Termorai.Dtos.Extraction;

/// <param name="AiValue">The model's suggestion, never a verified fact; <see cref="EffectiveValue"/> includes the human decision.</param>
/// <param name="Quality">The model's own assessment of the evidence, not a calibrated probability.</param>
public record ExtractedFieldDto(
    Guid Id,
    string FieldKey,
    FieldValueType ValueType,
    string? AiValue,
    string? AiEvidence,
    int? PageNumber,
    Guid? ChunkId,
    ExtractionQuality? Quality,
    string Model,
    string PromptVersion,
    string SchemaVersion,
    FieldReviewStatus ReviewStatus,
    string? HumanValue,
    string? EffectiveValue,
    string? ReviewNote,
    Guid? ReviewedByUserId,
    DateTime? ReviewedAt,
    bool AiChangedSinceReview
);
