using Wolverine.Attributes;

namespace Csiusa.IntegrationEvents.Booking;

// Published when a Customer books in a week that is not confirmed yet. It names no Specialist, not even the one it holds
// (ADR-0012).
[MessageIdentity("booking.requested")]
public sealed record BookingRequested(
    Guid BookingId,
    Guid CustomerId,
    string OrganizationName,
    string ServiceName,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt);
