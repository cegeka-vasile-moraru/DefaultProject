using DefaultProject.Modules.Booking.Contracts;
using DefaultProject.Modules.Booking.Infrastructure;

namespace DefaultProject.Modules.Booking.Application;

public sealed record ConfirmBooking(
    Guid BookingId,
    Guid CustomerId,
    Guid SpecialistId,
    Guid ServiceId,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt);

public static class ConfirmBookingHandler
{
    // AutoApplyTransactions wraps this in one EF Core transaction: the Booking row and the
    // outgoing BookingConfirmed envelope commit together (transactional Outbox).
    public static BookingConfirmed Handle(ConfirmBooking command, BookingDbContext db)
    {
        var booking = Domain.Booking.Confirm(command.BookingId, command.CustomerId,
            command.SpecialistId, command.ServiceId, command.StartsAt, command.EndsAt);

        db.Bookings.Add(booking);

        return new BookingConfirmed(booking.Id, booking.CustomerId, booking.SpecialistId,
            booking.ServiceId, booking.StartsAt, booking.EndsAt);
    }
}
