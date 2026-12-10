using Termorai.Enums;

namespace Termorai.Models.Comparison;

/// <param name="ChangeKey">Stable id of the aligned pair, used to remember that the change was reviewed.</param>
/// <param name="Similarity">Word-level similarity of the two texts, 0..1; 1 for identical text.</param>
public sealed record SectionChange(
    string ChangeKey,
    ChangeType ChangeType,
    string? Heading,
    string? BaseText,
    string? TargetText,
    int? BasePage,
    int? TargetPage,
    double Similarity);
