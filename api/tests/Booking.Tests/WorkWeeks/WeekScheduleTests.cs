using System.Globalization;
using Csiusa.Booking.Domain.WorkWeeks;
using static Csiusa.Booking.Tests.BookingTestData;

namespace Csiusa.Booking.Tests.WorkWeeks;

public sealed class WeekScheduleTests
{
    private static readonly TimeZoneInfo Chisinau = TimeZoneInfo.FindSystemTimeZoneById("Europe/Chisinau");

    [Fact]
    public void Free_times_are_a_quarter_apart_and_leave_room_for_the_whole_service()
    {
        var schedule = new WeekSchedule([HoursOf(Ana, 9, 10)], [], TimeZoneInfo.Utc);

        Assert.Equal([At(9), At(9, 15), At(9, 30)], schedule.FreeTimes(Ana.Id, Haircut.Duration));
    }

    [Fact]
    public void Free_times_stay_clear_of_bookings()
    {
        var schedule = new WeekSchedule([HoursOf(Ana, 9, 11)], [Book(At(9, 30)).Value], TimeZoneInfo.Utc);

        Assert.Equal([At(9), At(10), At(10, 15), At(10, 30)], schedule.FreeTimes(Ana.Id, Haircut.Duration));
    }

    [Fact]
    public void Free_times_are_on_the_quarter_even_when_the_hours_are_not()
    {
        var hours = new AvailableHours(Ana.Id, Today, new TimeOnly(9, 10), new TimeOnly(10, 5));

        var times = new WeekSchedule([hours], [], TimeZoneInfo.Utc).FreeTimes(Ana.Id, Haircut.Duration);

        Assert.Equal([At(9, 15), At(9, 30)], times);
    }

    [Fact]
    public void A_specialist_without_hours_has_no_free_times() =>
        Assert.Empty(Schedule().FreeTimes(Guid.NewGuid(), Haircut.Duration));

    // 2030-W13 ends on the Sunday the clocks go forward, 2030-W43 on the one they go back.
    [Theory]
    [InlineData("2030-03-30", 2)]
    [InlineData("2030-03-31", 3)]
    [InlineData("2030-10-26", 3)]
    [InlineData("2030-10-27", 2)]
    public void Nine_in_the_morning_stays_nine_when_the_clocks_change(string date, int offset)
    {
        var day = DateOnly.ParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        var hours = new AvailableHours(Ana.Id, day, new TimeOnly(9, 0), new TimeOnly(10, 0));

        var first = new WeekSchedule([hours], [], Chisinau).FreeTimes(Ana.Id, Haircut.Duration).First();

        Assert.Equal(new DateTimeOffset(day, new TimeOnly(9, 0), TimeSpan.FromHours(offset)), first);
    }

    // Midnight to six is five real hours the night the clocks go forward, and seven the night they go back.
    [Theory]
    [InlineData("2030-03-30", 6)]
    [InlineData("2030-03-31", 5)]
    [InlineData("2030-10-27", 7)]
    public void Free_times_neither_skip_nor_repeat_a_real_hour(string date, int realHours)
    {
        var day = DateOnly.ParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        var hours = new AvailableHours(Ana.Id, day, TimeOnly.MinValue, new TimeOnly(6, 0));

        var times = new WeekSchedule([hours], [], Chisinau).FreeTimes(Ana.Id, TimeSpan.FromMinutes(15)).ToList();

        Assert.Equal(realHours * 4, times.Distinct().Count());
        Assert.All(times.Zip(times.Skip(1)), pair => Assert.Equal(WeekSchedule.Step, pair.Second - pair.First));
    }

    [Fact]
    public void A_week_with_a_clock_change_is_an_hour_shorter_or_longer()
    {
        Assert.Equal(TimeSpan.FromHours(7 * 24 - 1), Length("2030-W13"));
        Assert.Equal(TimeSpan.FromHours(7 * 24 + 1), Length("2030-W43"));

        static TimeSpan Length(string text)
        {
            Assert.True(IsoWeek.TryParse(text, out var week));
            var period = Chisinau.TimeSlotOf(week);
            return period.EndsAt - period.StartsAt;
        }
    }
}
