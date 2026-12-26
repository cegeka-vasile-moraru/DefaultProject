using Csiusa.Booking.Domain.WorkWeeks;

namespace Csiusa.Booking.Tests.WorkWeeks;

public sealed class WorkWeekTests
{
    private static readonly DateOnly Monday = new(2030, 1, 7);
    private static readonly Guid Ana = new("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid Bogdan = new("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");

    [Fact]
    public void An_unconfirmed_week_proposes_the_hours_of_the_last_confirmed_one_on_the_same_weekdays()
    {
        var last = Week(Monday);
        last.SetHours(Ana, [Hours(Ana, Monday.AddDays(2), 9, 13)], Monday);
        last.Confirm(null, Monday);

        var proposed = Week(Monday.AddDays(21)).HoursAfter(last);

        Assert.Equal([Hours(Ana, Monday.AddDays(23), 9, 13)], proposed);
    }

    [Fact]
    public void A_proposal_leaves_out_what_changed_after_the_last_week_was_confirmed()
    {
        var last = Week(Monday);
        last.SetHours(Ana, [Hours(Ana, Monday, 9, 13)], Monday);
        last.Confirm(null, Monday);

        var sickDay = last.SetHours(Ana, [], Monday);

        Assert.False(sickDay.IsError);
        Assert.Empty(last.HoursAfter(null));
        Assert.Equal([Hours(Ana, Monday.AddDays(7), 9, 13)], Week(Monday.AddDays(7)).HoursAfter(last));
    }

    [Fact]
    public void Hours_entered_for_one_specialist_replace_only_their_proposal()
    {
        var last = Week(Monday);
        last.SetHours(Ana, [Hours(Ana, Monday, 9, 13)], Monday);
        last.SetHours(Bogdan, [Hours(Bogdan, Monday, 10, 14)], Monday);
        last.Confirm(null, Monday);
        var next = Week(Monday.AddDays(7));

        next.SetHours(Ana, [], Monday);

        Assert.Equal([Hours(Bogdan, Monday.AddDays(7), 10, 14)], next.HoursAfter(last));
    }

    [Fact]
    public void Confirming_makes_the_proposal_the_weeks_own_hours()
    {
        var last = Week(Monday);
        last.SetHours(Ana, [Hours(Ana, Monday, 9, 13)], Monday);
        last.Confirm(null, Monday);
        var next = Week(Monday.AddDays(7));

        Assert.False(next.Confirm(last, Monday).IsError);

        Assert.True(next.IsConfirmed);
        Assert.Equal([Hours(Ana, Monday.AddDays(7), 9, 13)], next.Hours);
        Assert.Equal(next.Hours, next.HoursWhenConfirmed);
    }

    [Fact]
    public void A_week_is_confirmed_only_once()
    {
        var week = Week(Monday);
        week.Confirm(null, Monday);

        Assert.Equal([WorkWeekErrors.AlreadyConfirmed.Code], week.Confirm(null, Monday).Codes());
    }

    [Fact]
    public void A_week_can_be_changed_and_confirmed_until_its_Sunday()
    {
        Assert.False(Week(Monday).SetHours(Ana, [], Monday.AddDays(6)).IsError);
        Assert.False(Week(Monday).Confirm(null, Monday.AddDays(6)).IsError);

        Assert.Equal([WorkWeekErrors.Over.Code], Week(Monday).SetHours(Ana, [], Monday.AddDays(7)).Codes());
        Assert.Equal([WorkWeekErrors.Over.Code], Week(Monday).Confirm(null, Monday.AddDays(7)).Codes());
    }

    [Fact]
    public void A_day_can_have_several_ranges_that_touch_but_do_not_overlap()
    {
        var touching = Week(Monday).SetHours(Ana, [Hours(Ana, Monday, 13, 18), Hours(Ana, Monday, 9, 13)], Monday);
        var overlapping = Week(Monday).SetHours(Ana, [Hours(Ana, Monday, 12, 18), Hours(Ana, Monday, 9, 13)], Monday);

        Assert.False(touching.IsError);
        Assert.Equal([WorkWeekErrors.HoursOverlap.Code], overlapping.Codes());
    }

    [Fact]
    public void Hours_must_be_in_the_week_and_end_after_they_start()
    {
        var nextWeek = Week(Monday).SetHours(Ana, [Hours(Ana, Monday.AddDays(7), 9, 13)], Monday);
        var pastMidnight = Week(Monday).SetHours(Ana, [Hours(Ana, Monday, 22, 2)], Monday);

        Assert.Equal([WorkWeekErrors.HoursOutsideTheWeek.Code], nextWeek.Codes());
        Assert.Equal([WorkWeekErrors.HoursEndBeforeStart.Code], pastMidnight.Codes());
    }

    private static WorkWeek Week(DateOnly monday) => WorkWeek.Start(Guid.NewGuid(), Guid.NewGuid(), IsoWeek.Of(monday));

    private static AvailableHours Hours(Guid specialistId, DateOnly date, int from, int to) =>
        new(specialistId, date, new TimeOnly(from, 0), new TimeOnly(to, 0));
}
