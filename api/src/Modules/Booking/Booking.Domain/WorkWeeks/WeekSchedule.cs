using Csiusa.Booking.Domain.Bookings;
using Csiusa.Booking.Domain.Specialists;

namespace Csiusa.Booking.Domain.WorkWeeks;

// The hours of an Organization's Specialists in one week, and the Bookings already in them.
public sealed class WeekSchedule(IEnumerable<AvailableHours> hours, IReadOnlyCollection<Bookings.Booking> bookings, TimeZoneInfo zone)
{
    // Free times start on the quarters of the clock. Every time zone is a whole number of quarters from UTC.
    public static readonly TimeSpan Step = TimeSpan.FromMinutes(15);

    private readonly ILookup<Guid, TimeSlot> _hours = hours.ToLookup(range => range.SpecialistId, zone.TimeSlotOf);

    // The whole of it within one range: a break in between is a break.
    public bool IsWorking(Guid specialistId, TimeSlot timeSlot) => _hours[specialistId].Any(range => range.Contains(timeSlot));

    // `except`: a request does not stand in its own way.
    public bool IsTaken(Guid specialistId, TimeSlot timeSlot, Bookings.Booking? except = null) => bookings.Any(booking =>
        booking.OccupiedSpecialistId == specialistId && booking.TimeSlot.Overlaps(timeSlot) && !booking.Equals(except));

    // Whoever can perform the Service then: of several, the one with the fewest Bookings this week.
    public Specialist? FindFree(IEnumerable<Specialist> specialists, Guid serviceId, TimeSlot timeSlot) => specialists
        .Where(specialist => specialist.CanPerform(serviceId)
            && IsWorking(specialist.Id, timeSlot) && !IsTaken(specialist.Id, timeSlot))
        .OrderBy(specialist => bookings.Count(booking => booking.OccupiedSpecialistId == specialist.Id))
        .ThenBy(specialist => specialist.Name, StringComparer.Ordinal)
        .FirstOrDefault();

    public IEnumerable<DateTimeOffset> FreeTimes(Guid specialistId, TimeSpan duration) =>
        from range in _hours[specialistId]
        from startsAt in StepsIn(range)
        let timeSlot = new TimeSlot(startsAt, startsAt + duration)
        where range.Contains(timeSlot) && !IsTaken(specialistId, timeSlot)
        select startsAt;

    private static IEnumerable<DateTimeOffset> StepsIn(TimeSlot range)
    {
        var sinceStep = range.StartsAt.Ticks % Step.Ticks;
        var first = sinceStep == 0 ? range.StartsAt : range.StartsAt.AddTicks(Step.Ticks - sinceStep);
        for (var startsAt = first; startsAt < range.EndsAt; startsAt += Step)
        {
            yield return startsAt;
        }
    }
}
