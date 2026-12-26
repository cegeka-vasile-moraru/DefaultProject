using Csiusa.Booking.Domain.WorkWeeks;
using Csiusa.DomainModel;
using ErrorOr;

namespace Csiusa.Booking.Domain.Bookings.Rules;

internal sealed record BookingMustFitTheSpecialistsHoursRule(WeekSchedule Schedule, Guid SpecialistId, TimeSlot TimeSlot) : IBusinessRule
{
    public Error Error => BookingErrors.OutsideHours;

    public bool IsBroken() => !Schedule.IsWorking(SpecialistId, TimeSlot);
}
