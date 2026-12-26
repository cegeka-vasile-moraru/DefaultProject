using Csiusa.Booking.Domain.WorkWeeks;
using Csiusa.DomainModel;
using ErrorOr;

namespace Csiusa.Booking.Domain.Bookings.Rules;

internal sealed record BookingCannotTakeATakenTimeRule(WeekSchedule Schedule, Guid SpecialistId, Booking Booking) : IBusinessRule
{
    public Error Error => BookingErrors.TimeTaken;

    public bool IsBroken() => Schedule.IsTaken(SpecialistId, Booking.TimeSlot, except: Booking);
}
