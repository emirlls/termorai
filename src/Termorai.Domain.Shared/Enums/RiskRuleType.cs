namespace Termorai.Enums;

/// <summary>The deterministic checks a workspace can configure; each has its own parameters.</summary>
public enum RiskRuleType
{
    MissingEndDate = 1,
    AutoRenewalShortNotice = 2,
    UnlimitedLiability = 3,
    UnilateralPriceChange = 4,
    MissingDataProtection = 5,
    LongPaymentTerm = 6,
    BroadTerminationPenalty = 7,
    ConflictingDates = 8
}
