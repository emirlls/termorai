using Termorai.Enums;

namespace Termorai.Dtos.Extraction;

/// <param name="Value">Required for a correction, in the field's normalized format.</param>
public record FieldReviewDto(
    FieldReviewAction Action,
    string? Value,
    string? Note
);
