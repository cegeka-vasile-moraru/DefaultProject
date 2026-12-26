using Csiusa.Booking.Domain.Bookings;
using ErrorOr;
using Wolverine;

namespace Csiusa.Booking.Application.Bookings;

// The Bookings that cannot go on after a change: hours taken away, a Specialist or an Organization that stops.
public sealed class AffectedBookings(IBookingDetailsReader details, BookingAnnouncer announcer)
{
    // Cancels them if that was asked for. If not, the error lists them, so call this before changing anything: what a
    // handler changed is saved even when it returns an error. Returns what to publish.
    public async Task<ErrorOr<OutgoingMessages>> CancelAsync(IReadOnlyList<Domain.Bookings.Booking> affected, bool cancelBookings,
        DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (affected.Count > 0 && !cancelBookings)
        {
            return BookingErrors.WouldBeCancelled(
                await details.ListAsync([.. affected.Select(booking => booking.Id)], cancellationToken));
        }

        foreach (var booking in affected)
        {
            booking.Cancel(now);
        }

        return await announcer.CancelledAsync(affected, cancellationToken);
    }
}
