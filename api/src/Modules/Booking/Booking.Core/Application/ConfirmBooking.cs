using Csiusa.Booking.Core.Domain;
using Csiusa.IntegrationEvents.Booking;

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
    public static BookingConfirmed Handle(ConfirmBooking command, IBookingRepository bookings)
    {
        var booking = Domain.Booking.Confirm(command.BookingId, command.CustomerId,
            command.SpecialistId, command.ServiceId, command.StartsAt, command.EndsAt);

        bookings.Add(booking);

        return new BookingConfirmed(booking.Id, booking.CustomerId, booking.SpecialistId,
            booking.ServiceId, booking.StartsAt, booking.EndsAt);
    }
}
