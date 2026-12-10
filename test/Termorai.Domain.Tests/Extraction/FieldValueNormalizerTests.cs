using Termorai.Enums;
using Shouldly;
using Xunit;

namespace Termorai.Extraction;

public class FieldValueNormalizerTests
{
    [Theory]
    [InlineData("2026-12-31", "2026-12-31")]
    [InlineData("31.12.2026", "2026-12-31")]
    [InlineData("05.01.2026", "2026-01-05")]
    [InlineData("5.1.2026", "2026-01-05")]
    [InlineData("31/12/2026", "2026-12-31")]
    [InlineData(" 31.12.2026 ", "2026-12-31")]
    public void Dates_written_the_Turkish_way_are_read_day_first(string value, string expected)
    {
        FieldValueNormalizer.TryNormalize(FieldValueType.Date, value, out var normalized).ShouldBeTrue();
        normalized.ShouldBe(expected);
    }

    [Theory]
    [InlineData("12/31/2026")]
    [InlineData("31.13.2026")]
    [InlineData("30.02.2026")]
    [InlineData("31.12.26")]
    [InlineData("2026.12.31")]
    [InlineData("31 Aralık 2026")]
    public void Other_or_impossible_dates_are_still_refused(string value)
    {
        FieldValueNormalizer.TryNormalize(FieldValueType.Date, value, out var normalized).ShouldBeFalse();
        normalized.ShouldBeNull();
    }
}
