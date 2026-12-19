using Csiusa.Booking.Core.Application;
using Csiusa.Booking.Core.Domain.Bookings;
using Csiusa.IntegrationEvents.Booking;
using Microsoft.Extensions.Time.Testing;

namespace Csiusa.Booking.Tests.Application;

// The handler called directly, as IntegrationEventTests says: "a unit test checks the returned tuple without a bus".
public sealed class ConfirmBookingHandlerTests
{
    private readonly InMemoryBookingRepository _bookings = new();

    [Fact]
    public void A_valid_booking_is_added_and_its_BookingConfirmed_returned_to_publish()
    {
        var command = BookingTestData.ValidCommand();

        var (result, confirmed) = ConfirmBookingHandler.Handle(command, _bookings, BookingTestData.FixedClock());

        Assert.False(result.IsError);
        Assert.Equal(command.BookingId, Assert.Single(_bookings.Added).Id);
        Assert.Equal(
            new BookingConfirmed(command.BookingId, command.CustomerId, command.SpecialistId, command.ServiceId,
                command.StartsAt, command.EndsAt),
            confirmed);
    }

    // "It checks for errors before adding anything to a repository: Wolverine calls SaveChanges whenever the
    // handler returns, error or not."
    [Fact]
    public void A_rejected_booking_adds_nothing_and_returns_no_event()
    {
        var command = BookingTestData.ValidCommand() with { EndsAt = BookingTestData.StartsAt };

        var (result, confirmed) = ConfirmBookingHandler.Handle(command, _bookings, BookingTestData.FixedClock());

        Assert.Equal([BookingErrors.TimeSlotEndsBeforeStart.Code], result.Codes());
        Assert.Empty(_bookings.Added);
        Assert.Null(confirmed);
    }

    // The handler passes its clock's "now" into the domain: once the clock passes the start, the same command fails.
    [Fact]
    public void The_handler_judges_the_past_by_its_clock()
    {
        var time = new FakeTimeProvider(BookingTestData.Now);
        time.Advance(TimeSpan.FromDays(2));

        var (result, _) = ConfirmBookingHandler.Handle(BookingTestData.ValidCommand(), _bookings,
            BookingTestData.FixedClock(time));

        Assert.Equal([BookingErrors.StartsInThePast.Code], result.Codes());
    }
}
