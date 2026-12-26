using Csiusa.Booking.Domain.Bookings.Rules;
using Csiusa.Booking.Domain.Services;
using Csiusa.Booking.Domain.Specialists;
using Csiusa.Booking.Domain.WorkWeeks;
using Csiusa.DomainModel;
using ErrorOr;

namespace Csiusa.Booking.Domain.Bookings;

public sealed class Booking : AggregateRoot
{
    private Booking() { }

    public Guid OrganizationId { get; private set; }
    public Guid CustomerId { get; private set; }
    public Guid SpecialistId { get; private set; }
    public Guid ServiceId { get; private set; }
    public DateTimeOffset StartsAt { get; private set; }
    public DateTimeOffset EndsAt { get; private set; }

    public TimeSlot TimeSlot => new(StartsAt, EndsAt);

    // What can be said about a start time without knowing whose it is.
    public static ErrorOr<Success> CheckStart(DateTimeOffset startsAt, DateTimeOffset now) => BusinessRule.Check(
        new BookingCannotStartInThePastRule(startsAt, now),
        new BookingCannotStartMoreThanEightWeeksAheadRule(startsAt, now),
        new BookingMustStartOnAQuarterHourRule(startsAt));

    // `schedule` is the one of the week it starts in. Its WorkWeek must be locked, or someone else could take the
    // same time before this Booking is saved.
    public static ErrorOr<Booking> Confirm(Guid id, Guid customerId, Service service, Specialist specialist,
        DateTimeOffset startsAt, WeekSchedule schedule, DateTimeOffset now)
    {
        var start = CheckStart(startsAt, now);
        if (start.IsError)
        {
            return start.Errors;
        }

        var timeSlot = service.TimeSlotFrom(startsAt);
        var rules = BusinessRule.Check(
            new BookingSpecialistMustPerformTheServiceRule(specialist, service.Id),
            new BookingMustFitTheSpecialistsHoursRule(schedule, specialist.Id, timeSlot),
            new BookingCannotTakeATakenTimeRule(schedule, specialist.Id, timeSlot));

        if (rules.IsError)
        {
            return rules.Errors;
        }

        return new Booking
        {
            Id = id,
            OrganizationId = service.OrganizationId,
            CustomerId = customerId,
            SpecialistId = specialist.Id,
            ServiceId = service.Id,
            StartsAt = timeSlot.StartsAt,
            EndsAt = timeSlot.EndsAt,
        };
    }
}
