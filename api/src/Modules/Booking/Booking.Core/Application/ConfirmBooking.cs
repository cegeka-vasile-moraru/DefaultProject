using Csiusa.Booking.Core.Domain;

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
    // calls SaveChanges when this returns. Everything the module must change for a confirmed
    // Booking happens here, directly, inside that transaction.
    public static void Handle(ConfirmBooking command, IBookingRepository bookings)
    {
        var booking = Domain.Booking.Confirm(command.BookingId, command.CustomerId,
            command.SpecialistId, command.ServiceId, command.StartsAt, command.EndsAt);

        bookings.Add(booking);
    }
}
