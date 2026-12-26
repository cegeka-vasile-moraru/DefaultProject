using Csiusa.Booking.Application.Bookings;
using Csiusa.Booking.Domain.Specialists;
using Csiusa.Booking.Domain.WorkWeeks;
using Csiusa.Time;
using ErrorOr;
using FluentValidation;
using Wolverine;
using Wolverine.Attributes;

namespace Csiusa.Booking.Application.WorkWeeks;

// CancelBookings: whether to go on when hours are taken away from a confirmed week that have Bookings in them.
public sealed record SetSpecialistHours(
    [property: Audit] Guid OrganizationId,
    IsoWeek Week,
    [property: Audit] Guid SpecialistId,
    IReadOnlyList<EnteredHours> Hours,
    bool CancelBookings);

public sealed record EnteredHours(DateOnly Date, TimeOnly From, TimeOnly To);

public sealed class SetSpecialistHoursValidator : AbstractValidator<SetSpecialistHours>
{
    public SetSpecialistHoursValidator()
    {
        RuleFor(command => command.Hours).NotNull();
        RuleForEach(command => command.Hours).NotNull();
    }
}

public static class SetSpecialistHoursHandler
{
    public static async Task<(ErrorOr<Updated> Result, OutgoingMessages Messages)> Handle(SetSpecialistHours command,
        WeekLoader weeks, ISpecialistRepository specialists, AffectedBookings affectedBookings, ILocalTime localTime, IDateTimeProvider clock,
        CancellationToken cancellationToken)
    {
        if (await weeks.LockAsync(command.OrganizationId, command.Week, cancellationToken) is not { } week
            || await specialists.FindAsync(command.OrganizationId, command.SpecialistId, cancellationToken) is null)
        {
            return (SpecialistErrors.NotFound, []);
        }

        var now = new DateTimeOffset(clock.UtcNow);
        var today = localTime.Zone.DateOf(now);
        var hours = command.Hours
            .Select(entered => new AvailableHours(command.SpecialistId, entered.Date, entered.From, entered.To))
            .ToList();
        var check = week.WorkWeek.CheckHours(hours, today);
        if (check.IsError)
        {
            return (check.Errors, []);
        }

        // Requests are looked at when the week is confirmed, so before that nothing is affected.
        var schedule = new WeekSchedule(hours, week.Bookings, localTime.Zone);
        var affected = week.Bookings
            .Where(booking => booking.SpecialistId == command.SpecialistId && booking.IsAhead(now)
                && !schedule.IsWorking(command.SpecialistId, booking.TimeSlot))
            .ToList();
        var cancelled = await affectedBookings.CancelAsync(affected, command.CancelBookings, now, cancellationToken);
        if (cancelled.IsError)
        {
            return (cancelled.Errors, []);
        }

        week.WorkWeek.SetHours(command.SpecialistId, hours, today);
        return (Result.Updated, cancelled.Value);
    }
}
