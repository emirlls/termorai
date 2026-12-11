namespace Termorai.Enums;

/// <summary>Overdue is not a status: it is an open obligation whose due date has passed.</summary>
public enum ObligationStatus
{
    Open = 0,
    Completed = 1,
    Dismissed = 2
}
