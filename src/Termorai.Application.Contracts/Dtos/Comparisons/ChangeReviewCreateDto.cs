using System;
using Termorai.Enums;

namespace Termorai.Dtos.Comparisons;

public record ChangeReviewCreateDto(
    Guid BaseVersionId,
    Guid TargetVersionId,
    string ChangeKey,
    ChangeType ChangeType,
    string? Note
);
