using Csiusa.DomainModel;
using ErrorOr;

namespace Csiusa.Booking.Domain.WorkWeeks.Rules;

internal sealed record WorkWeekHoursMustEndAfterTheyStartRule(IReadOnlyList<AvailableHours> Hours) : IBusinessRule
{
    public Error Error => WorkWeekErrors.HoursEndBeforeStart;

    public bool IsBroken() => Hours.Any(hours => hours.To <= hours.From);
}
