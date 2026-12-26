using Csiusa.DomainModel;
using ErrorOr;

namespace Csiusa.Booking.Domain.Bookings.Rules;

internal sealed record BookingMustBeOpenRule(BookingStatus Status) : IBusinessRule
{
    public Error Error => BookingErrors.AlreadyClosed;

    public bool IsBroken() => Status is not (BookingStatus.Requested or BookingStatus.Confirmed);
}
