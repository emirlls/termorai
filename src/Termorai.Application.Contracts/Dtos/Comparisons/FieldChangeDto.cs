using Termorai.Enums;

namespace Termorai.Dtos.Comparisons;

public record FieldChangeDto(
    string FieldKey,
    string? BaseValue,
    string? TargetValue,
    ChangeType ChangeType
);
