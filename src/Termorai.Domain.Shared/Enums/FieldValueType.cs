namespace Termorai.Enums;

/// <summary>How an extracted value is normalized and validated.</summary>
public enum FieldValueType
{
    Text = 1,

    /// <summary>ISO date, yyyy-MM-dd.</summary>
    Date = 2,
    Number = 3,

    /// <summary>Amount with a dot as decimal separator.</summary>
    Money = 4,

    /// <summary>Whole days.</summary>
    Duration = 5,
    Boolean = 6,

    /// <summary>ISO 4217 currency code.</summary>
    Currency = 7,

    /// <summary>Semicolon-separated party names with their role, "Name (Role)".</summary>
    PartyList = 8
}
