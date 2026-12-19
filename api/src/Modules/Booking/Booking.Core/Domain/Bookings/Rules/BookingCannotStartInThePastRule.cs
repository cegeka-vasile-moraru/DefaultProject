using Csiusa.DomainModel;
using ErrorOr;

namespace Csiusa.Booking.Core.Domain.Bookings.Rules;

// A placeholder, like BookingCannotLastLongerThanEightHoursRule: both show the pattern until the real Booking rules
// land with the "Decide Booking aggregate boundaries" ticket (#14).
internal sealed record BookingCannotStartInThePastRule(DateTimeOffset StartsAt, DateTimeOffset Now) : IBusinessRule
{
    public Error Error => BookingErrors.StartsInThePast;

    public bool IsBroken() => StartsAt < Now;
}
