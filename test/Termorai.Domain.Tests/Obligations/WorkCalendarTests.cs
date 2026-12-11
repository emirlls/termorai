using System;
using Termorai.Calendars;
using Termorai.Enums;
using Shouldly;
using Xunit;

namespace Termorai.Obligations;

public class WorkCalendarTests
{
    // 2027-10-29 (Friday) is Republic Day.
    private static readonly WorkCalendar Calendar = new([new DateOnly(2027, 10, 29)]);

    [Theory]
    [InlineData("2027-10-28", true)]
    [InlineData("2027-10-29", false)]
    [InlineData("2027-10-30", false)]
    [InlineData("2027-11-01", true)]
    public void Weekends_and_holidays_are_not_business_days(string date, bool expected) =>
        Calendar.IsBusinessDay(DateOnly.Parse(date)).ShouldBe(expected);

    [Theory]
    [InlineData(BusinessDayRule.None, "2027-10-30")]
    [InlineData(BusinessDayRule.PreviousBusinessDay, "2027-10-28")]
    [InlineData(BusinessDayRule.NextBusinessDay, "2027-11-01")]
    public void A_day_off_moves_as_the_rule_says(BusinessDayRule rule, string expected) =>
        Calendar.Adjust(new DateOnly(2027, 10, 30), rule).ShouldBe(DateOnly.Parse(expected));

    [Fact]
    public void Business_days_skip_weekends_and_holidays_both_ways()
    {
        Calendar.AddBusinessDays(new DateOnly(2027, 10, 27), 3).ShouldBe(new DateOnly(2027, 11, 2));
        Calendar.AddBusinessDays(new DateOnly(2027, 11, 2), -3).ShouldBe(new DateOnly(2027, 10, 27));
        Calendar.AddBusinessDays(new DateOnly(2027, 10, 30), 0).ShouldBe(new DateOnly(2027, 10, 30));
    }

    [Fact]
    public void Offsets_count_in_their_unit()
    {
        var anchor = new DateOnly(2027, 1, 31);
        Calendar.Offset(anchor, 10, ObligationOffsetUnit.Days).ShouldBe(new DateOnly(2027, 2, 10));
        Calendar.Offset(anchor, 1, ObligationOffsetUnit.Months).ShouldBe(new DateOnly(2027, 2, 28));
        Calendar.Offset(anchor, -1, ObligationOffsetUnit.BusinessDays).ShouldBe(new DateOnly(2027, 1, 29));
    }
}
