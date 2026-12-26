using Csiusa.Booking.Application.WorkWeeks;
using Csiusa.Booking.Domain.Bookings;
using Csiusa.Booking.Domain.Specialists;
using Csiusa.Booking.Domain.WorkWeeks;
using Csiusa.IntegrationEvents.Booking;
using Csiusa.Time;
using ErrorOr;
using FluentValidation;
using Wolverine.Attributes;

namespace Csiusa.Booking.Application.Bookings;

// The Organization gives a request a Specialist, which confirms it.
public sealed record AssignSpecialist(Guid OrganizationId, [property: Audit] Guid BookingId, Guid SpecialistId);

public sealed class AssignSpecialistValidator : AbstractValidator<AssignSpecialist>
{
    public AssignSpecialistValidator() => RuleFor(command => command.SpecialistId).NotEmpty();
}

public static class AssignSpecialistHandler
{
    public static async Task<(ErrorOr<Updated> Result, BookingConfirmed? Event)> Handle(AssignSpecialist command, WeekLoader weeks,
        ISpecialistRepository specialists, IDateTimeProvider clock, CancellationToken cancellationToken)
    {
        if (await weeks.LockWithBookingAsync(command.OrganizationId, command.BookingId, cancellationToken) is not var (week, booking))
        {
            return (BookingErrors.NotFound, null);
        }

        if (await specialists.FindAsync(command.OrganizationId, command.SpecialistId, cancellationToken)
            is not { IsActive: true } specialist)
        {
            return (SpecialistErrors.NotFound, null);
        }

        if (!week.WorkWeek.IsConfirmed)
        {
            return (WorkWeekErrors.NotConfirmed, null);
        }

        var assigned = booking.Assign(specialist, week.Schedule, new DateTimeOffset(clock.UtcNow));
        if (assigned.IsError)
        {
            return (assigned.Errors, null);
        }

        BookingTelemetry.RecordConfirmed();
        return (Result.Updated, booking.ToConfirmed());
    }
}
