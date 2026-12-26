using Csiusa.Booking.Application.Bookings;
using Csiusa.Booking.Domain.Bookings;

namespace Csiusa.Booking.Tests.Bookings;

// Booking.Confirm and its business rules: what a Booking may be, at the edges of each rule.
public sealed class BookingTests
{
    private static readonly DateTimeOffset Now = BookingTestData.Now;

    [Fact]
    public void A_valid_booking_is_confirmed_with_the_values_it_was_given()
    {
        var command = BookingTestData.ValidCommand();

        var booking = command.ConfirmAt(Now).Value;

        Assert.Equal(command.BookingId, booking.Id);
        Assert.Equal(command.CustomerId, booking.CustomerId);
        Assert.Equal(command.SpecialistId, booking.SpecialistId);
        Assert.Equal(command.ServiceId, booking.ServiceId);
        Assert.Equal(command.StartsAt, booking.StartsAt);
        Assert.Equal(command.EndsAt, booking.EndsAt);
    }

    [Fact]
    public void A_booking_may_start_right_now_and_last_exactly_eight_hours()
    {
        var command = BookingTestData.ValidCommand() with { StartsAt = Now, EndsAt = Now.AddHours(8) };

        Assert.False(command.ConfirmAt(Now).IsError);
    }

    [Fact]
    public void A_booking_that_ends_when_it_starts_is_rejected()
    {
        var command = BookingTestData.ValidCommand() with { EndsAt = BookingTestData.StartsAt };

        Assert.Equal([BookingErrors.TimeSlotEndsBeforeStart.Code], command.ConfirmAt(Now).Codes());
    }

    [Fact]
    public void A_booking_longer_than_eight_hours_is_rejected()
    {
        var command = BookingTestData.ValidCommand() with { EndsAt = BookingTestData.StartsAt.AddHours(8).AddTicks(1) };

        Assert.Equal([BookingErrors.TimeSlotTooLong.Code], command.ConfirmAt(Now).Codes());
    }

    [Fact]
    public void A_booking_that_starts_before_now_is_rejected()
    {
        var command = BookingTestData.ValidCommand() with { StartsAt = Now.AddTicks(-1), EndsAt = Now.AddMinutes(30) };

        Assert.Equal([BookingErrors.StartsInThePast.Code], command.ConfirmAt(Now).Codes());
    }

    // BusinessRule.Check reports every broken rule, so the caller fixes them all in one go.
    [Fact]
    public void Every_broken_rule_is_reported_at_once()
    {
        var command = BookingTestData.ValidCommand() with { StartsAt = Now.AddDays(-1), EndsAt = Now.AddDays(-1).AddHours(10) };

        Assert.Equal(
            [BookingErrors.StartsInThePast.Code, BookingErrors.TimeSlotTooLong.Code],
            command.ConfirmAt(Now).Codes().Order(StringComparer.Ordinal));
    }
}
