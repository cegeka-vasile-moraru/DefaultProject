using Csiusa.DomainModel;
using ErrorOr;

namespace Csiusa.Booking.Domain.Bookings.Rules;

internal sealed record BookingCannotHaveStartedRule(DateTimeOffset StartsAt, DateTimeOffset Now) : IBusinessRule
{
    public Error Error => BookingErrors.AlreadyStarted;

    public bool IsBroken() => StartsAt <= Now;
}
