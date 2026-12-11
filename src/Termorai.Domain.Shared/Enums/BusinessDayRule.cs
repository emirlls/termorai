namespace Termorai.Enums;

/// <summary>What happens to a due date on a weekend or a holiday of the workspace.</summary>
public enum BusinessDayRule
{
    /// <summary>The date stays as it is.</summary>
    None = 0,

    /// <summary>The last business day before it, e.g. for a notice that has to arrive in time.</summary>
    PreviousBusinessDay = 1,

    /// <summary>The first business day after it, e.g. for a payment.</summary>
    NextBusinessDay = 2
}
