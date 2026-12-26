using Csiusa.DomainModel;
using ErrorOr;

namespace Csiusa.Booking.Domain.Bookings.Rules;

internal sealed record BookingMustBeRequestedRule(BookingStatus Status) : IBusinessRule
{
    public Error Error => BookingErrors.NotRequested;

    public bool IsBroken() => Status != BookingStatus.Requested;
}
