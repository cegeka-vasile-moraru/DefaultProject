using Csiusa.Booking.Domain.Specialists;
using Csiusa.Booking.Domain.WorkWeeks;
using Csiusa.Time;
using ErrorOr;
using FluentValidation;
using Wolverine.Attributes;

namespace Csiusa.Booking.Application.WorkWeeks;

public sealed record SetSpecialistHours(
    [property: Audit] Guid OrganizationId,
    IsoWeek Week,
    [property: Audit] Guid SpecialistId,
    IReadOnlyList<EnteredHours> Hours);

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
    public static async Task<ErrorOr<Updated>> Handle(SetSpecialistHours command, IWorkWeekRepository workWeeks,
        ISpecialistRepository specialists, ILocalTime localTime, IDateTimeProvider clock, CancellationToken cancellationToken)
    {
        if (await workWeeks.LockAsync(command.OrganizationId, command.Week, cancellationToken) is not { } workWeek
            || await specialists.FindAsync(command.OrganizationId, command.SpecialistId, cancellationToken) is null)
        {
            return SpecialistErrors.NotFound;
        }

        var hours = command.Hours.Select(entered => new AvailableHours(command.SpecialistId, entered.Date, entered.From, entered.To));
        var set = workWeek.SetHours(command.SpecialistId, [.. hours], localTime.Zone.DateOf(clock.UtcNow));
        return set.IsError ? set.Errors : Result.Updated;
    }
}
