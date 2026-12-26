using Csiusa.Booking.Domain.Bookings;
using Csiusa.Booking.Domain.WorkWeeks;

namespace Csiusa.Booking.Application.WorkWeeks;

public sealed class WeekLoader(IWorkWeekRepository workWeeks, IBookingRepository bookings, ILocalTime localTime)
{
    // Only to look: anyone may change it meanwhile.
    public async Task<LoadedWeek> ReadAsync(Guid organizationId, IsoWeek week, CancellationToken cancellationToken) =>
        await LoadAsync(
            await workWeeks.FindAsync(organizationId, week, cancellationToken) ?? WorkWeek.Start(Guid.Empty, organizationId, week),
            cancellationToken);

    // Before changing anything in the week. Null when there is no such Organization.
    public async Task<LoadedWeek?> LockAsync(Guid organizationId, IsoWeek week, CancellationToken cancellationToken) =>
        await workWeeks.LockAsync(organizationId, week, cancellationToken) is { } workWeek
            ? await LoadAsync(workWeek, cancellationToken)
            : null;

    public Task<LoadedWeek?> LockAsync(Guid organizationId, DateTimeOffset startsAt, CancellationToken cancellationToken) =>
        LockAsync(organizationId, IsoWeek.Of(localTime.Zone.DateOf(startsAt)), cancellationToken);

    // Every week that can have a Booking still to come, before a change to all of them. In calendar order, so that two
    // such changes never wait for each other. Null when there is no such Organization.
    public async Task<IReadOnlyList<LoadedWeek>?> LockUpcomingAsync(Guid organizationId, DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var weeks = new List<LoadedWeek>();
        var last = localTime.Zone.DateOf(now.AddDays(Domain.Bookings.Booking.MaxDaysAhead));
        for (var week = IsoWeek.Of(localTime.Zone.DateOf(now)); week.Monday <= last; week = IsoWeek.Of(week.Monday.AddDays(7)))
        {
            if (await LockAsync(organizationId, week, cancellationToken) is not { } locked)
            {
                return null;
            }

            weeks.Add(locked);
        }

        return weeks;
    }

    // The Booking is one of the week's Bookings, read after the lock.
    public async Task<(LoadedWeek Week, Domain.Bookings.Booking Booking)?> LockWithBookingAsync(Guid organizationId, Guid bookingId,
        CancellationToken cancellationToken)
    {
        // Its start never changes, so it is safe to know before the lock.
        if (await bookings.FindAsync(organizationId, bookingId, cancellationToken) is not { } found
            || await LockAsync(organizationId, found.StartsAt, cancellationToken) is not { } week)
        {
            return null;
        }

        return (week, week.Bookings.Single(booking => booking.Id == bookingId));
    }

    private async Task<LoadedWeek> LoadAsync(WorkWeek workWeek, CancellationToken cancellationToken)
    {
        var lastConfirmed = workWeek.IsConfirmed
            ? null
            : await workWeeks.FindLastConfirmedBeforeAsync(workWeek.OrganizationId, workWeek.Week, cancellationToken);
        var inWeek = await bookings.ListAsync(workWeek.OrganizationId, localTime.Zone.TimeSlotOf(workWeek.Week), cancellationToken);
        return new LoadedWeek(workWeek, lastConfirmed, inWeek,
            new WeekSchedule(workWeek.HoursAfter(lastConfirmed), inWeek, localTime.Zone));
    }
}
