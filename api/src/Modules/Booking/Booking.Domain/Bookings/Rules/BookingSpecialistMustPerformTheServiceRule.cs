using Csiusa.Booking.Domain.Specialists;
using Csiusa.DomainModel;
using ErrorOr;

namespace Csiusa.Booking.Domain.Bookings.Rules;

internal sealed record BookingSpecialistMustPerformTheServiceRule(Specialist Specialist, Guid ServiceId) : IBusinessRule
{
    public Error Error => BookingErrors.ServiceNotPerformed;

    public bool IsBroken() => !Specialist.ServiceIds.Contains(ServiceId);
}
