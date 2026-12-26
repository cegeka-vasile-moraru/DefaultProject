using Wolverine.Attributes;

namespace Csiusa.IntegrationEvents.Booking;

// Published when a Confirmed Booking moves to another Specialist, who is the one it names.
[MessageIdentity("booking.specialist-changed")]
public sealed record BookingSpecialistChanged(
    Guid BookingId,
    Guid CustomerId,
    string OrganizationName,
    string ServiceName,
    string SpecialistName,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt);
