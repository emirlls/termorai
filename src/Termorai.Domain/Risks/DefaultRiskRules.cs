using System.Collections.Generic;
using Termorai.Enums;
using Termorai.Models.Risks;

namespace Termorai.Risks;

/// <summary>The rules every new workspace starts with; administrators can disable or tune them.</summary>
public static class DefaultRiskRules
{
    public static IReadOnlyList<DefaultRiskRule> All { get; } =
    [
        new(RiskRuleType.MissingEndDate, "Bitiş tarihi bulunamadı", RiskSeverity.Medium, new RiskRuleParameters()),
        new(RiskRuleType.AutoRenewalShortNotice, "Otomatik yenileme ve kısa bildirim süresi", RiskSeverity.High,
            new RiskRuleParameters(RiskRuleEvaluator.DefaultMinNoticeDays)),
        new(RiskRuleType.UnlimitedLiability, "Sınırsız sorumluluk ifadesi", RiskSeverity.Critical, new RiskRuleParameters()),
        new(RiskRuleType.UnilateralPriceChange, "Tek taraflı fiyat değişikliği", RiskSeverity.High, new RiskRuleParameters()),
        new(RiskRuleType.MissingDataProtection, "Kişisel veri koruma maddesi bulunamadı", RiskSeverity.Medium, new RiskRuleParameters()),
        new(RiskRuleType.LongPaymentTerm, "Uzun ödeme vadesi", RiskSeverity.Low, new RiskRuleParameters(RiskRuleEvaluator.DefaultMaxPaymentDays)),
        new(RiskRuleType.BroadTerminationPenalty, "Fesih cezası ifadesi", RiskSeverity.Medium, new RiskRuleParameters()),
        new(RiskRuleType.ConflictingDates, "Çelişkili tarihler", RiskSeverity.High, new RiskRuleParameters())
    ];
}
