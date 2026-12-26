using Csiusa.Booking.Application.WorkWeeks;
using Csiusa.Booking.Domain.Bookings;
using ErrorOr;
using Wolverine;
using Wolverine.Attributes;

namespace Csiusa.Booking.Application.Bookings;

public sealed record DeclineBooking(Guid OrganizationId, [property: Audit] Guid BookingId);

public static class DeclineBookingHandler
{
    public static async Task<(ErrorOr<Updated> Result, OutgoingMessages Messages)> Handle(DeclineBooking command,
        WeekLoader weeks, BookingAnnouncer announcer, CancellationToken cancellationToken)
    {
        if (await weeks.LockWithBookingAsync(command.OrganizationId, command.BookingId, cancellationToken) is not var (_, booking))
        {
            return (BookingErrors.NotFound, []);
        }

        var declined = booking.Decline();
        return declined.IsError
            ? (declined.Errors, [])
            : (Result.Updated, await announcer.DeclinedAsync(booking, cancellationToken));
    }
}
