using Csiusa.Booking.Application.Bookings;
using Csiusa.Booking.Application.WorkWeeks;
using Csiusa.Time;
using ErrorOr;
using Wolverine;

namespace Csiusa.Booking.Application.Organizations;

// An inactive and a deleted Organization keep none of the Bookings still to come, requests included.
public sealed class OrganizationClosing(WeekLoader weeks, AffectedBookings affectedBookings, IDateTimeProvider clock)
{
    // Call it before changing the Organization, as with AffectedBookings, and publish what it returns.
    public async Task<ErrorOr<OutgoingMessages>> SettleAsync(Guid organizationId, bool cancelBookings, CancellationToken cancellationToken)
    {
        var now = new DateTimeOffset(clock.UtcNow);
        var upcoming = await weeks.LockUpcomingAsync(organizationId, now, cancellationToken) ?? [];
        var affected = upcoming.SelectMany(week => week.Bookings).Where(booking => booking.IsAhead(now)).ToList();
        return await affectedBookings.CancelAsync(affected, cancelBookings, now, cancellationToken);
    }
}
