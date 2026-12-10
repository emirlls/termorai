using Termorai.Enums;

namespace Termorai.Dtos.Comparisons;

/// <param name="ChangeType">Added: raised only for the target version; Removed: raised only for the base version.</param>
public record FindingChangeDto(
    RiskRuleType? RuleType,
    RiskSeverity Severity,
    string MessageCode,
    ChangeType ChangeType
);
