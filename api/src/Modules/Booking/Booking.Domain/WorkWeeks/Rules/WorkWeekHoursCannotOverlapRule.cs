using Csiusa.DomainModel;
using ErrorOr;

namespace Csiusa.Booking.Domain.WorkWeeks.Rules;

// One range may start when another ends.
internal sealed record WorkWeekHoursCannotOverlapRule(IReadOnlyList<AvailableHours> Hours) : IBusinessRule
{
    public Error Error => WorkWeekErrors.HoursOverlap;

    public bool IsBroken()
    {
        var ordered = Hours.OrderBy(hours => hours.Date).ThenBy(hours => hours.From).ToList();
        return ordered.Zip(ordered.Skip(1)).Any(pair => pair.First.Date == pair.Second.Date && pair.Second.From < pair.First.To);
    }
}
