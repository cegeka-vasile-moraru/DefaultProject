using Csiusa.DomainModel;
using ErrorOr;

namespace Csiusa.Booking.Core.Domain.Bookings.Rules;

// Hypothetical: a fixed limit until Workshops set their own opening hours.
internal sealed record BookingCannotLastLongerThanEightHoursRule(DateTimeOffset StartsAt, DateTimeOffset EndsAt) : IBusinessRule
{
    private static readonly TimeSpan MaxDuration = TimeSpan.FromHours(8);

    public Error Error => BookingErrors.TimeSlotTooLong;

    public bool IsBroken() => EndsAt - StartsAt > MaxDuration;
}
