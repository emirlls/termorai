using Termorai.Enums;

namespace Termorai.Models.Risks;

public sealed record DefaultRiskRule(RiskRuleType RuleType, string Name, RiskSeverity Severity, RiskRuleParameters Parameters);
