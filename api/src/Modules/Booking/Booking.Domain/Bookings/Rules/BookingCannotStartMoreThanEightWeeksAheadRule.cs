using Csiusa.DomainModel;
using ErrorOr;

namespace Csiusa.Booking.Domain.Bookings.Rules;

internal sealed record BookingCannotStartMoreThanEightWeeksAheadRule(DateTimeOffset StartsAt, DateTimeOffset Now) : IBusinessRule
{
    private const int DaysAhead = 8 * 7;

    public Error Error => BookingErrors.StartsTooFarAhead;

    public bool IsBroken() => StartsAt > Now.AddDays(DaysAhead);
}
