using Csiusa.Booking.Application.Services;
using Csiusa.Booking.Domain.Bookings;
using Csiusa.Booking.Domain.Specialists;
using Csiusa.Booking.Domain.WorkWeeks;
using Csiusa.Time;
using ErrorOr;
using Wolverine.Attributes;

namespace Csiusa.Booking.Application.WorkWeeks;

// When a Service can be booked in a week: at one Specialist, or without a SpecialistId at any of them. In a week that is
// not confirmed yet only the second is possible, on its proposed hours.
public sealed record FindFreeTimes([property: Audit] Guid OrganizationId, IsoWeek Week, Guid ServiceId, Guid? SpecialistId);

// Times are the possible starts, in local time.
public sealed record FreeTimes(string Week, bool IsConfirmed, IReadOnlyList<DateTimeOffset> Times);

public static class FindFreeTimesHandler
{
    public static async Task<ErrorOr<FreeTimes>> Handle(FindFreeTimes query, ActiveServices activeServices,
        ISpecialistRepository specialists, WeekLoader weeks, ILocalTime localTime, IDateTimeProvider clock,
        CancellationToken cancellationToken)
    {
        var service = await activeServices.FindAsync(query.OrganizationId, query.ServiceId, cancellationToken);
        if (service.IsError)
        {
            return service.Errors;
        }

        var candidates = (await specialists.ListAsync(query.OrganizationId, cancellationToken))
            .Where(specialist => specialist.IsActive && (query.SpecialistId is null || specialist.Id == query.SpecialistId))
            .ToList();
        if (query.SpecialistId is not null && candidates.Count == 0)
        {
            return SpecialistErrors.NotFound;
        }

        var week = await weeks.ReadAsync(query.OrganizationId, query.Week, cancellationToken);
        if (!week.WorkWeek.IsConfirmed && query.SpecialistId is not null)
        {
            return WorkWeekErrors.NotConfirmed;
        }

        if (!week.WorkWeek.IsConfirmed && !service.Value.IsDefault)
        {
            return BookingErrors.ServiceNotDefault;
        }

        var now = new DateTimeOffset(clock.UtcNow);

        var times = candidates
            .Where(specialist => specialist.CanPerform(query.ServiceId))
            .SelectMany(specialist => week.Schedule.FreeTimes(specialist.Id, service.Value.Duration))
            .Distinct()
            .Order()
            .Where(startsAt => !Domain.Bookings.Booking.CheckStart(startsAt, now).IsError)
            .Select(startsAt => TimeZoneInfo.ConvertTime(startsAt, localTime.Zone));
        return new FreeTimes(query.Week.ToString(), week.WorkWeek.IsConfirmed, [.. times]);
    }
}
