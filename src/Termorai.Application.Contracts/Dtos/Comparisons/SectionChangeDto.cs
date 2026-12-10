using System;
using Termorai.Enums;

namespace Termorai.Dtos.Comparisons;

public record SectionChangeDto(
    string ChangeKey,
    ChangeType ChangeType,
    string? Heading,
    string? BaseText,
    string? TargetText,
    int? BasePage,
    int? TargetPage,
    double Similarity,
    bool IsReviewed,
    Guid? ReviewedByUserId,
    DateTime? ReviewedAt
);
