using Csiusa.Booking.Application.Services;
using Csiusa.Booking.Domain.Organizations;
using Csiusa.Booking.Domain.Services;
using Csiusa.Booking.Domain.Specialists;
using Csiusa.Booking.Domain.WorkWeeks;
using Csiusa.Time;
using ErrorOr;
using Wolverine.Attributes;

namespace Csiusa.Booking.Application.WorkWeeks;

// When a Service can be booked, for the calendars: every day from today to the last that can be booked, also one without
// free times.
public sealed record FindFreeDays([property: Audit] Guid OrganizationId, Guid ServiceId);

public sealed record FreeDay(DateOnly Date, bool IsConfirmed, IReadOnlyList<FreeTime> Times, IReadOnlyList<BookedTime> Booked);

// StartsAt is in local time. SpecialistIds are those the Customer has to choose from: none where a Booking is made without
// choosing one (ADR-0012).
public sealed record FreeTime(DateTimeOffset StartsAt, IReadOnlyList<Guid> SpecialistIds);

// When an active Specialist is taken, by any Service, in local time. Anyone can see it, so it never says who booked or
// what. Only where the Customer chooses the Specialist: whom a request holds is not shown (ADR-0012).
public sealed record BookedTime(DateTimeOffset StartsAt, DateTimeOffset EndsAt, Guid SpecialistId);

public static class FindFreeDaysHandler
{
    public static async Task<ErrorOr<IReadOnlyList<FreeDay>>> Handle(FindFreeDays query, ActiveServices activeServices,
        IOrganizationRepository organizations, ISpecialistRepository specialists, WeekLoader weeks, ILocalTime localTime,
        IDateTimeProvider clock, CancellationToken cancellationToken)
    {
        var service = await activeServices.FindAsync(query.OrganizationId, query.ServiceId, cancellationToken);
        if (service.IsError)
        {
            return service.Errors;
        }

        var showsSpecialists = await organizations.FindAsync(query.OrganizationId, cancellationToken) is { Profile.ShowsSpecialists: true };
        var active = (await specialists.ListAsync(query.OrganizationId, cancellationToken))
            .Where(specialist => specialist.IsActive)
            .ToList();
        var performers = active.Where(specialist => specialist.CanPerform(query.ServiceId)).ToList();

        var now = new DateTimeOffset(clock.UtcNow);
        var today = localTime.Zone.DateOf(now);
        var last = localTime.Zone.DateOf(now.AddDays(Domain.Bookings.Booking.MaxDaysAhead));
        var days = new List<FreeDay>();
        for (var monday = IsoWeek.Of(today).Monday; monday <= last; monday = monday.AddDays(7))
        {
            var week = await weeks.ReadAsync(query.OrganizationId, IsoWeek.Of(monday), cancellationToken);
            var times = FreeTimes(week, service.Value).ToLookup(time => DateOnly.FromDateTime(time.StartsAt.DateTime));
            var booked = BookedTimes(week).ToLookup(time => DateOnly.FromDateTime(time.StartsAt.DateTime));
            days.AddRange(Enumerable.Range(0, 7)
                .Select(monday.AddDays)
                .Where(date => date >= today && date <= last)
                .Select(date => new FreeDay(date, week.WorkWeek.IsConfirmed, [.. times[date]], [.. booked[date]])));
        }

        return days;

        IEnumerable<FreeTime> FreeTimes(LoadedWeek week, Service booked) =>
            from specialist in week.WorkWeek.IsConfirmed || booked.IsDefault ? performers : []
            from startsAt in week.Schedule.FreeTimes(specialist.Id, booked.Duration)
            where !Domain.Bookings.Booking.CheckStart(startsAt, now).IsError
            group specialist.Id by startsAt into free
            orderby free.Key
            select new FreeTime(TimeZoneInfo.ConvertTime(free.Key, localTime.Zone),
                week.WorkWeek.IsConfirmed && showsSpecialists ? [.. free] : []);

        IEnumerable<BookedTime> BookedTimes(LoadedWeek week) =>
            from booking in week.WorkWeek.IsConfirmed && showsSpecialists ? week.Bookings : []
            join specialist in active on booking.OccupiedSpecialistId equals specialist.Id
            orderby booking.StartsAt
            select new BookedTime(TimeZoneInfo.ConvertTime(booking.StartsAt, localTime.Zone),
                TimeZoneInfo.ConvertTime(booking.EndsAt, localTime.Zone), specialist.Id);
    }
}
