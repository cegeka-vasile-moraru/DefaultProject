using Wolverine.Attributes;

namespace Csiusa.IntegrationEvents.Booking;

// Published when the Customer or the Organization cancels a Booking, also when its Specialist became unavailable.
[MessageIdentity("booking.cancelled")]
public sealed record BookingCancelled(
    Guid BookingId,
    Guid CustomerId,
    string OrganizationName,
    string ServiceName,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt);
