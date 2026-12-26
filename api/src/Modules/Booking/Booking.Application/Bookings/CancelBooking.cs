using Csiusa.Booking.Application.WorkWeeks;
using Csiusa.Booking.Domain.Bookings;
using Csiusa.Time;
using ErrorOr;
using Wolverine;
using Wolverine.Attributes;

namespace Csiusa.Booking.Application.Bookings;

// CustomerId: the Customer who cancels, for whom only their own Bookings exist. Null when the Organization does.
public sealed record CancelBooking(Guid OrganizationId, [property: Audit] Guid BookingId, Guid? CustomerId);

public static class CancelBookingHandler
{
    public static async Task<(ErrorOr<Updated> Result, OutgoingMessages Messages)> Handle(CancelBooking command,
        WeekLoader weeks, BookingAnnouncer announcer, IDateTimeProvider clock, CancellationToken cancellationToken)
    {
        if (await weeks.LockWithBookingAsync(command.OrganizationId, command.BookingId, cancellationToken) is not var (_, booking)
            || command.CustomerId is { } customerId && booking.CustomerId != customerId)
        {
            return (BookingErrors.NotFound, []);
        }

        var cancelled = booking.Cancel(new DateTimeOffset(clock.UtcNow));
        return cancelled.IsError
            ? (cancelled.Errors, [])
            : (Result.Updated, await announcer.CancelledAsync([booking], cancellationToken));
    }
}
