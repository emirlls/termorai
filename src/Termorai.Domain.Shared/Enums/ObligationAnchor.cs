namespace Termorai.Enums;

/// <summary>What a manual obligation's due date is counted from: a fixed date, or a date field of the contract.</summary>
public enum ObligationAnchor
{
    FixedDate = 0,
    StartDate = 1,
    EffectiveDate = 2,
    EndDate = 3
}
