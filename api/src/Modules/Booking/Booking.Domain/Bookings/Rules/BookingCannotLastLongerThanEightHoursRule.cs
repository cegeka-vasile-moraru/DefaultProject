using Csiusa.DomainModel;
using ErrorOr;

namespace Csiusa.Booking.Domain.Bookings.Rules;

// A placeholder, until the end comes from the Service's duration (#27).
internal sealed record BookingCannotLastLongerThanEightHoursRule(DateTimeOffset StartsAt, DateTimeOffset EndsAt) : IBusinessRule
{
    private static readonly TimeSpan MaxDuration = TimeSpan.FromHours(8);

    public Error Error => BookingErrors.TimeSlotTooLong;

    public bool IsBroken() => EndsAt - StartsAt > MaxDuration;
}
