using Csiusa.Booking.Domain.Bookings.Rules;
using Csiusa.Booking.Domain.Services;
using Csiusa.Booking.Domain.Specialists;
using Csiusa.Booking.Domain.WorkWeeks;
using Csiusa.DomainModel;
using ErrorOr;

namespace Csiusa.Booking.Domain.Bookings;

// Every `schedule` below is the one of the week the Booking starts in. Its WorkWeek must be locked, or someone else
// could take the same time before this Booking is saved.
public sealed class Booking : AggregateRoot
{
    public const int MaxDaysAhead = 8 * 7;

    private Booking() { }

    public Guid OrganizationId { get; private set; }
    public Guid CustomerId { get; private set; }
    public Guid ServiceId { get; private set; }
    public DateTimeOffset StartsAt { get; private set; }
    public DateTimeOffset EndsAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public BookingStatus Status { get; private set; }

    // Only once Confirmed.
    public Guid? SpecialistId { get; private set; }

    // Whose time a request keeps free. It can still change, so it is never shown to the Customer (ADR-0012).
    public Guid? HeldSpecialistId { get; private set; }

    public TimeSlot TimeSlot => new(StartsAt, EndsAt);

    // Nobody can be booked elsewhere at this time but them.
    public Guid? OccupiedSpecialistId => Status switch
    {
        BookingStatus.Requested => HeldSpecialistId,
        BookingStatus.Confirmed => SpecialistId,
        _ => null,
    };

    // What can be said about a start time without knowing whose it is.
    public static ErrorOr<Success> CheckStart(DateTimeOffset startsAt, DateTimeOffset now) => BusinessRule.Check(
        new BookingCannotStartInThePastRule(startsAt, now),
        new BookingCannotStartMoreThanEightWeeksAheadRule(startsAt, now),
        new BookingMustStartOnAQuarterHourRule(startsAt));

    // In a confirmed WorkWeek, where the Customer chooses the Specialist.
    public static ErrorOr<Booking> Confirm(Guid id, Guid customerId, Service service, Specialist specialist,
        DateTimeOffset startsAt, WeekSchedule schedule, DateTimeOffset now)
    {
        var start = CheckStart(startsAt, now);
        if (start.IsError)
        {
            return start.Errors;
        }

        var booking = Create(id, customerId, service, startsAt, now);
        var rules = booking.CheckSpecialist(specialist, schedule);
        if (rules.IsError)
        {
            return rules.Errors;
        }

        booking.ConfirmWith(specialist.Id);
        return booking;
    }

    // In a confirmed WorkWeek of an Organization that does not show its Specialists: whoever is free.
    public static ErrorOr<Booking> ConfirmWithAnyone(Guid id, Guid customerId, Service service,
        IReadOnlyCollection<Specialist> specialists, DateTimeOffset startsAt, WeekSchedule schedule, DateTimeOffset now) =>
        schedule.FindFree(specialists, service.Id, service.TimeSlotFrom(startsAt)) is { } free
            ? Confirm(id, customerId, service, free, startsAt, schedule, now)
            : BookingErrors.NobodyFree;

    // In a WorkWeek that is not confirmed yet: holds whoever is free.
    public static ErrorOr<Booking> Request(Guid id, Guid customerId, Service service, IReadOnlyCollection<Specialist> specialists,
        DateTimeOffset startsAt, WeekSchedule schedule, DateTimeOffset now)
    {
        var start = CheckStart(startsAt, now);
        if (start.IsError)
        {
            return start.Errors;
        }

        var booking = Create(id, customerId, service, startsAt, now);
        var free = schedule.FindFree(specialists, service.Id, booking.TimeSlot);
        var rules = BusinessRule.Check(
            new BookingRequestMustBeForADefaultServiceRule(service),
            new BookingRequestNeedsAFreeSpecialistRule(free));

        if (rules.IsError)
        {
            return rules.Errors;
        }

        booking.HeldSpecialistId = free?.Id;
        return booking;
    }

    // The Organization gives a request a Specialist, or a Confirmed Booking another one.
    public ErrorOr<Success> Assign(Specialist specialist, WeekSchedule schedule, DateTimeOffset now)
    {
        var state = BusinessRule.Check(
            new BookingMustBeOpenRule(Status),
            new BookingCannotHaveStartedRule(StartsAt, now));
        if (state.IsError)
        {
            return state.Errors;
        }

        var rules = CheckSpecialist(specialist, schedule);
        if (rules.IsError)
        {
            return rules.Errors;
        }

        ConfirmWith(specialist.Id);
        return Result.Success;
    }

    public ErrorOr<Success> Decline()
    {
        var rules = BusinessRule.Check(new BookingMustBeRequestedRule(Status));
        if (rules.IsError)
        {
            return rules.Errors;
        }

        Status = BookingStatus.Declined;
        HeldSpecialistId = null;
        return Result.Success;
    }

    // By the Customer or the Organization, until it starts.
    public ErrorOr<Success> Cancel(DateTimeOffset now)
    {
        var rules = BusinessRule.Check(
            new BookingMustBeOpenRule(Status),
            new BookingCannotHaveStartedRule(StartsAt, now));
        if (rules.IsError)
        {
            return rules.Errors;
        }

        Status = BookingStatus.Cancelled;
        HeldSpecialistId = null;
        return Result.Success;
    }

    // Whether it can still be cancelled.
    public bool IsAhead(DateTimeOffset now) => Status is BookingStatus.Requested or BookingStatus.Confirmed && StartsAt > now;

    internal void ConfirmWith(Guid specialistId)
    {
        Status = BookingStatus.Confirmed;
        SpecialistId = specialistId;
        HeldSpecialistId = null;
    }

    internal void Hold(Guid? specialistId) => HeldSpecialistId = specialistId;

    private static Booking Create(Guid id, Guid customerId, Service service, DateTimeOffset startsAt, DateTimeOffset now)
    {
        var timeSlot = service.TimeSlotFrom(startsAt);
        return new Booking
        {
            Id = id,
            OrganizationId = service.OrganizationId,
            CustomerId = customerId,
            ServiceId = service.Id,
            StartsAt = timeSlot.StartsAt,
            EndsAt = timeSlot.EndsAt,
            CreatedAt = now,
            Status = BookingStatus.Requested,
        };
    }

    private ErrorOr<Success> CheckSpecialist(Specialist specialist, WeekSchedule schedule) => BusinessRule.Check(
        new BookingSpecialistMustPerformTheServiceRule(specialist, ServiceId),
        new BookingMustFitTheSpecialistsHoursRule(schedule, specialist.Id, TimeSlot),
        new BookingCannotTakeATakenTimeRule(schedule, specialist.Id, this));
}
