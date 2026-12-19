using Csiusa.DomainModel;
using ErrorOr;

namespace Csiusa.Booking.Core.Domain.Bookings.Rules;

internal sealed record BookingMustEndAfterItStartsRule(DateTimeOffset StartsAt, DateTimeOffset EndsAt) : IBusinessRule
{
    public Error Error => BookingErrors.TimeSlotEndsBeforeStart;

    public bool IsBroken() => EndsAt <= StartsAt;
}
