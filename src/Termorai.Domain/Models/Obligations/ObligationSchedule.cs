using System;
using Termorai.Calendars;
using Termorai.Enums;

namespace Termorai.Models.Obligations;

/// <summary>
/// How a manual obligation's date is found: a fixed date, or a contract date field moved by a signed offset
/// ("10 business days before the end date" is <c>EndDate, -10, BusinessDays</c>).
/// </summary>
public sealed record ObligationSchedule(ObligationAnchor Anchor, int Offset, ObligationOffsetUnit Unit)
{
    public static ObligationSchedule Fixed { get; } = new(ObligationAnchor.FixedDate, 0, ObligationOffsetUnit.Days);

    public bool IsRelative => Anchor != ObligationAnchor.FixedDate;

    /// <summary>The date the anchor value gives; the fixed date itself for a fixed schedule.</summary>
    public DateOnly Resolve(DateOnly anchorValue, WorkCalendar calendar) =>
        IsRelative ? calendar.Offset(anchorValue, Offset, Unit) : anchorValue;
}
