using System;
using System.Collections.Generic;
using Termorai.Enums;

namespace Termorai.Dtos.Risks;

public record RiskRuleDto(
    Guid Id,
    RiskRuleType RuleType,
    string Name,
    string? Description,
    RiskSeverity Severity,
    bool IsEnabled,
    int Version,
    int? ThresholdDays,
    IReadOnlyList<string> ExtraKeywords
);
