using System;
using System.Collections.Generic;
using System.Linq;
using Termorai.Enums;

namespace Termorai.Calendars;

/// <summary>Business days of a workspace: Monday to Friday except its holidays.</summary>
public sealed class WorkCalendar
{
    private readonly HashSet<DateOnly> _holidays;

    public WorkCalendar(IEnumerable<DateOnly> holidays)
    {
        _holidays = holidays.ToHashSet();
    }

    /// <summary>Weekends only, for a workspace without holidays.</summary>
    public static WorkCalendar WeekendsOnly { get; } = new([]);

    public bool IsBusinessDay(DateOnly date) =>
        date.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday) && !_holidays.Contains(date);

    /// <summary>Moves a date off a weekend or holiday as the rule says.</summary>
    public DateOnly Adjust(DateOnly date, BusinessDayRule rule)
    {
        var step = rule switch
        {
            BusinessDayRule.PreviousBusinessDay => -1,
            BusinessDayRule.NextBusinessDay => 1,
            _ => 0
        };
        if (step == 0)
        {
            return date;
        }

        while (!IsBusinessDay(date))
        {
            date = date.AddDays(step);
        }

        return date;
    }

    /// <summary>The date <paramref name="count"/> business days later (earlier when negative); 0 is the date itself.</summary>
    public DateOnly AddBusinessDays(DateOnly date, int count)
    {
        var step = Math.Sign(count);
        for (var left = Math.Abs(count); left > 0;)
        {
            date = date.AddDays(step);
            if (IsBusinessDay(date))
            {
                left--;
            }
        }

        return date;
    }

    /// <param name="offset">Signed: negative counts back from <paramref name="anchor"/>.</param>
    public DateOnly Offset(DateOnly anchor, int offset, ObligationOffsetUnit unit) => unit switch
    {
        ObligationOffsetUnit.BusinessDays => AddBusinessDays(anchor, offset),
        ObligationOffsetUnit.Months => anchor.AddMonths(offset),
        _ => anchor.AddDays(offset)
    };
}
