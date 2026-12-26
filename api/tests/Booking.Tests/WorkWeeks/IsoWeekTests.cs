using System.Globalization;
using Csiusa.Booking.Domain.WorkWeeks;

namespace Csiusa.Booking.Tests.WorkWeeks;

public sealed class IsoWeekTests
{
    // The ISO year is not always the calendar's: the first days of 2027 are still in week 53 of 2026.
    [Theory]
    [InlineData("2027-W01", "2027-01-04", "2027-01-10")]
    [InlineData("2026-W53", "2026-12-28", "2027-01-03")]
    [InlineData("2025-W01", "2024-12-30", "2025-01-05")]
    public void A_week_runs_from_Monday_to_Sunday(string text, string monday, string sunday)
    {
        Assert.True(IsoWeek.TryParse(text, out var week));

        Assert.Equal((DateOnly.Parse(monday, CultureInfo.InvariantCulture), DateOnly.Parse(sunday, CultureInfo.InvariantCulture)), (week.Monday, week.Sunday));
        Assert.Equal(text, week.ToString());
        Assert.Equal([week, week], [IsoWeek.Of(week.Monday), IsoWeek.Of(week.Sunday)]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1")]
    [InlineData("2027-01")]
    [InlineData("2027-W00")]
    [InlineData("2027-W53")]
    [InlineData("2027-W1 ")]
    [InlineData("0000-W01")]
    public void Anything_else_is_not_a_week(string? text) => Assert.False(IsoWeek.TryParse(text, out _));
}
