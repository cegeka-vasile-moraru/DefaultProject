using Csiusa.Booking.Core.Domain;
using Csiusa.Booking.Core.Domain.Events;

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
    // Wolverine sees the DbContext behind IBookingRepository and wraps this in one EF Core transaction:
    // the Booking row and the outgoing BookingConfirmed envelope commit together (transactional Outbox).
    public static BookingConfirmed Handle(ConfirmBooking command, IBookingRepository bookings)
    {
        var booking = Domain.Booking.Confirm(command.BookingId, command.CustomerId,
            command.SpecialistId, command.ServiceId, command.StartsAt, command.EndsAt);

        bookings.Add(booking);

        return new BookingConfirmed(booking.Id, booking.CustomerId, booking.SpecialistId,
            booking.ServiceId, booking.StartsAt, booking.EndsAt);
    }
}
