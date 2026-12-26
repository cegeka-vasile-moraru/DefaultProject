using Csiusa.Booking.Domain.WorkWeeks;
using Csiusa.DomainModel;
using ErrorOr;

namespace Csiusa.Booking.Domain.Bookings.Rules;

// Only what is offered as a free time can be booked.
internal sealed record BookingMustStartOnAQuarterHourRule(DateTimeOffset StartsAt) : IBusinessRule
{
    public Error Error => BookingErrors.StartsBetweenSteps;

    public bool IsBroken() => StartsAt.UtcTicks % WeekSchedule.Step.Ticks != 0;
}
