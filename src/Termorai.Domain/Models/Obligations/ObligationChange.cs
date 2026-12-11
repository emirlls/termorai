using System;
using Termorai.Enums;

namespace Termorai.Models.Obligations;

/// <summary>
/// A change the contract fields call for: a new scheduled date, or removing the obligation. It waits for a person;
/// until they accept it the obligation keeps its date.
/// </summary>
public sealed record ObligationChange(ObligationChangeKind Kind, DateOnly? ScheduledDate)
{
    public static ObligationChange Reschedule(DateOnly scheduledDate) => new(ObligationChangeKind.Reschedule, scheduledDate);

    public static ObligationChange Remove() => new(ObligationChangeKind.Remove, null);
}
