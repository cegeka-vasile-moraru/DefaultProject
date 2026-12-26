using Csiusa.Booking.Application.Bookings;
using Csiusa.Booking.Application.WorkWeeks;
using Csiusa.Booking.Domain.Bookings;
using Csiusa.Booking.Domain.Specialists;
using Csiusa.Time;
using ErrorOr;
using Wolverine;

namespace Csiusa.Booking.Application.Specialists;

// What an inactive and a deleted Specialist leave behind: Confirmed Bookings to cancel, and requests to pass on.
public sealed class SpecialistDeparture(WeekLoader weeks, ISpecialistRepository specialists, AffectedBookings affectedBookings,
    IDateTimeProvider clock)
{
    // Call it before changing the Specialist, as with AffectedBookings, and publish what it returns.
    public async Task<ErrorOr<OutgoingMessages>> SettleAsync(Guid organizationId, Guid specialistId, bool cancelBookings,
        CancellationToken cancellationToken)
    {
        var now = new DateTimeOffset(clock.UtcNow);
        var upcoming = await weeks.LockUpcomingAsync(organizationId, now, cancellationToken) ?? [];

        var affected = upcoming.SelectMany(week => week.Bookings)
            .Where(booking => booking.SpecialistId == specialistId && booking.IsAhead(now))
            .ToList();
        var cancelled = await affectedBookings.CancelAsync(affected, cancelBookings, now, cancellationToken);
        if (cancelled.IsError)
        {
            return cancelled.Errors;
        }

        var all = await specialists.ListAsync(organizationId, cancellationToken);
        foreach (var week in upcoming)
        {
            BookingRequests.MoveAwayFrom(specialistId, week.Bookings, all, week.Schedule);
        }

        return cancelled;
    }
}
