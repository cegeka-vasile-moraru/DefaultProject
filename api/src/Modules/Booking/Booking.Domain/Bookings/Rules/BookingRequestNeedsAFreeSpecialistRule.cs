using Csiusa.Booking.Domain.Specialists;
using Csiusa.DomainModel;
using ErrorOr;

namespace Csiusa.Booking.Domain.Bookings.Rules;

internal sealed record BookingRequestNeedsAFreeSpecialistRule(Specialist? Free) : IBusinessRule
{
    public Error Error => BookingErrors.NobodyFree;

    public bool IsBroken() => Free is null;
}
