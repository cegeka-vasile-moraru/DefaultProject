using Csiusa.DomainModel;
using ErrorOr;

namespace Csiusa.Booking.Domain.WorkWeeks.Rules;

internal sealed record WorkWeekHoursMustBeInTheWeekRule(IsoWeek Week, IReadOnlyList<AvailableHours> Hours) : IBusinessRule
{
    public Error Error => WorkWeekErrors.HoursOutsideTheWeek;

    public bool IsBroken() => Hours.Any(hours => !Week.Contains(hours.Date));
}
