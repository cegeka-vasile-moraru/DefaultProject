using Csiusa.Booking.Domain.Services;
using Csiusa.DomainModel;
using ErrorOr;

namespace Csiusa.Booking.Domain.Bookings.Rules;

internal sealed record BookingRequestMustBeForADefaultServiceRule(Service Service) : IBusinessRule
{
    public Error Error => BookingErrors.ServiceNotDefault;

    public bool IsBroken() => !Service.IsDefault;
}
