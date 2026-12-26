using Csiusa.Booking.Application.Bookings;
using Csiusa.Booking.Domain.Bookings;
using Csiusa.Booking.Domain.Organizations;
using Csiusa.Booking.Domain.Specialists;
using Csiusa.Booking.Domain.WorkWeeks;
using Csiusa.Time;
using ErrorOr;
using Wolverine;
using Wolverine.Attributes;

namespace Csiusa.Booking.Application.WorkWeeks;

// Confirms the hours of every Specialist, and with them the requests that fit.
public sealed record ConfirmWorkWeek([property: Audit] Guid OrganizationId, IsoWeek Week);

public static class ConfirmWorkWeekHandler
{
    public static async Task<(ErrorOr<Updated> Result, OutgoingMessages Messages)> Handle(ConfirmWorkWeek command,
        IOrganizationRepository organizations, WeekLoader weeks, ISpecialistRepository specialists, ILocalTime localTime,
        IDateTimeProvider clock, CancellationToken cancellationToken)
    {
        if (await weeks.LockAsync(command.OrganizationId, command.Week, cancellationToken) is not { } week
            || await organizations.FindAsync(command.OrganizationId, cancellationToken) is null)
        {
            return (OrganizationErrors.NotFound, []);
        }

        var now = new DateTimeOffset(clock.UtcNow);
        var confirmed = week.WorkWeek.Confirm(week.LastConfirmed, localTime.Zone.DateOf(now));
        if (confirmed.IsError)
        {
            return (confirmed.Errors, []);
        }

        // The schedule already has the hours that were just confirmed: they are what the week proposed.
        var bookings = BookingRequests.Confirm(week.Bookings,
            await specialists.ListAsync(command.OrganizationId, cancellationToken), week.Schedule, now);

        var messages = new OutgoingMessages();
        foreach (var booking in bookings)
        {
            BookingTelemetry.RecordConfirmed();
            messages.Add(booking.ToConfirmed());
        }

        return (Result.Updated, messages);
    }
}
