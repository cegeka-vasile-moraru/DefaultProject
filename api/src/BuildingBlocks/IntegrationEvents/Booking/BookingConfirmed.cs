using Wolverine.Attributes;

namespace Csiusa.IntegrationEvents.Booking;

// Published by the Booking module when a Booking is confirmed: at once, or when a request gets its Specialist. The
// identity is the name stored with the message in the Outbox and Inbox, so moving or renaming this type never strands
// messages in flight. Its times have the local offset, as in every event here.
// Flow: the README's component and module diagrams.
[MessageIdentity("booking.confirmed")]
public sealed record BookingConfirmed(
    Guid BookingId,
    Guid CustomerId,
    string OrganizationName,
    string ServiceName,
    string SpecialistName,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt);
