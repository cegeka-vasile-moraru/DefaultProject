using Csiusa.Booking.Domain.Bookings;
using Csiusa.Booking.Domain.Specialists;
using Csiusa.Booking.Domain.WorkWeeks;
using static Csiusa.Booking.Tests.BookingTestData;

namespace Csiusa.Booking.Tests.Bookings;

// Booking.Confirm and its business rules, at the edges of each rule.
public sealed class BookingTests
{
    [Fact]
    public void A_booking_takes_as_long_as_its_service()
    {
        var booking = Book(At(9)).Value;

        Assert.Equal((OrganizationId, Haircut.Id, Ana.Id), (booking.OrganizationId, booking.ServiceId, booking.SpecialistId));
        Assert.Equal(new TimeSlot(At(9), At(9, 30)), booking.TimeSlot);
    }

    [Fact]
    public void A_start_with_another_offset_is_the_same_time()
    {
        var booking = Book(At(9).ToOffset(TimeSpan.FromHours(2))).Value;

        Assert.Equal((At(9), TimeSpan.Zero), (booking.StartsAt, booking.StartsAt.Offset));
    }

    [Fact]
    public void A_booking_may_start_right_now_and_exactly_eight_weeks_ahead()
    {
        Assert.False(Domain.Bookings.Booking.CheckStart(Now, Now).IsError);
        Assert.False(Domain.Bookings.Booking.CheckStart(Now.AddDays(56), Now).IsError);

        Assert.Equal([BookingErrors.StartsInThePast.Code], Book(Now.AddMinutes(-15)).Codes());
        Assert.Equal([BookingErrors.StartsTooFarAhead.Code], Book(Now.AddDays(56).AddMinutes(15)).Codes());
    }

    // BusinessRule.Check reports every broken rule, so the caller fixes them all in one go.
    [Fact]
    public void Every_broken_rule_is_reported_at_once() =>
        Assert.Equal([BookingErrors.StartsInThePast.Code, BookingErrors.StartsBetweenSteps.Code], Book(Now.AddMinutes(-20)).Codes());

    [Fact]
    public void The_specialist_must_perform_the_service()
    {
        var bogdan = Specialist.Create(Guid.NewGuid(), OrganizationId, "Bogdan", []);

        var booking = Book(At(9), new WeekSchedule([HoursOf(bogdan, 9, 13)], [], TimeZoneInfo.Utc), bogdan);

        Assert.Equal([BookingErrors.ServiceNotPerformed.Code], booking.Codes());
    }

    [Theory]
    [InlineData(8, 45)]
    [InlineData(12, 45)]
    [InlineData(13, 0)]
    [InlineData(17, 45)]
    public void The_whole_service_must_fit_one_range_of_hours(int hour, int minute) =>
        Assert.Equal([BookingErrors.OutsideHours.Code], Book(At(hour, minute)).Codes());

    [Theory]
    [InlineData(9, 45)]
    [InlineData(10, 0)]
    [InlineData(10, 15)]
    public void A_time_that_overlaps_another_booking_of_the_specialist_is_taken(int hour, int minute)
    {
        var schedule = Schedule(Book(At(10)).Value);

        Assert.Equal([BookingErrors.TimeTaken.Code], Book(At(hour, minute), schedule).Codes());
    }

    [Fact]
    public void Bookings_may_follow_each_other_without_a_pause()
    {
        var schedule = Schedule(Book(At(10)).Value);

        Assert.False(Book(At(9, 30), schedule).IsError);
        Assert.False(Book(At(10, 30), schedule).IsError);
    }
}
