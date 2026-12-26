using Csiusa.DomainModel;
using ErrorOr;

namespace Csiusa.Booking.Domain.Bookings.Rules;

internal sealed record BookingCannotStartMoreThanEightWeeksAheadRule(DateTimeOffset StartsAt, DateTimeOffset Now) : IBusinessRule
{
    public Error Error => BookingErrors.StartsTooFarAhead;

    public bool IsBroken() => StartsAt > Now.AddDays(Booking.MaxDaysAhead);
}
