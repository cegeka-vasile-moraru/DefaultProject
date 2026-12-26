using Wolverine.Attributes;

namespace Csiusa.IntegrationEvents.Booking;

// Published when the Organization declines a request, or nobody answered it before it started.
[MessageIdentity("booking.declined")]
public sealed record BookingDeclined(
    Guid BookingId,
    Guid CustomerId,
    string OrganizationName,
    string ServiceName,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt);
