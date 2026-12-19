using Csiusa.DomainModel;
using ErrorOr;

namespace Csiusa.Booking.Core.Domain.Bookings.Rules;

internal sealed record BookingCannotStartInThePastRule(DateTimeOffset StartsAt, DateTimeOffset Now) : IBusinessRule
{
    public Error Error => BookingErrors.StartsInThePast;

    public bool IsBroken() => StartsAt < Now;
}
