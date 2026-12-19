using Csiusa.Booking.Core.Domain.Bookings;
using Csiusa.IntegrationEvents.Booking;
using Csiusa.Time;
using ErrorOr;

namespace Csiusa.Booking.Core.Application;

public sealed record ConfirmBooking(
    Guid BookingId,
    Guid CustomerId,
    Guid SpecialistId,
    Guid ServiceId,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt);

public static class ConfirmBookingHandler
{
    // One use case, one transaction: Wolverine sees the DbContext behind IBookingRepository and
    // calls SaveChanges when this returns. The returned integration event is written to the Outbox
    // in that same transaction, so it goes out if and only if the Booking is stored.
    //
    // The caller asks for the ErrorOr<Created> through IMessageBus.InvokeAsync<ErrorOr<Created>>, so
    // Wolverine hands it back instead of publishing it. On an expected failure nothing is added and the
    // event is null, which Wolverine does not cascade: SaveChanges still runs, but has nothing to write.
    public static (ErrorOr<Created> Result, BookingConfirmed? Event) Handle(ConfirmBooking command,
        IBookingRepository bookings, IDateTimeProvider clock)
    {
        var confirmed = Domain.Bookings.Booking.Confirm(command.BookingId, command.CustomerId,
            command.SpecialistId, command.ServiceId, command.StartsAt, command.EndsAt, new DateTimeOffset(clock.UtcNow));

        if (confirmed.IsError)
        {
            return (confirmed.Errors, null);
        }

        var booking = confirmed.Value;
        bookings.Add(booking);

        return (Result.Created, new BookingConfirmed(booking.Id, booking.CustomerId, booking.SpecialistId,
            booking.ServiceId, booking.StartsAt, booking.EndsAt));
    }
}
