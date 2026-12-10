using System.Collections.Generic;
using Termorai.Enums;

namespace Termorai.Dtos.Risks;

public record RiskRuleUpdateDto(
    string Name,
    string? Description,
    RiskSeverity Severity,
    bool IsEnabled,
    int? ThresholdDays,
    IReadOnlyList<string>? ExtraKeywords
);
