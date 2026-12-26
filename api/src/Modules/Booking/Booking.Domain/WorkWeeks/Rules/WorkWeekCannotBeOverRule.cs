using Csiusa.DomainModel;
using ErrorOr;

namespace Csiusa.Booking.Domain.WorkWeeks.Rules;

internal sealed record WorkWeekCannotBeOverRule(IsoWeek Week, DateOnly Today) : IBusinessRule
{
    public Error Error => WorkWeekErrors.Over;

    public bool IsBroken() => Today > Week.Sunday;
}
