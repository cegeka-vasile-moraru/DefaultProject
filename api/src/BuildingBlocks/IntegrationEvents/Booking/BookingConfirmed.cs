using Wolverine.Attributes;

namespace Csiusa.IntegrationEvents.Booking;

// Published by the Booking module when a Booking is confirmed. The identity is the name stored with
// the message in the Outbox and Inbox, so moving or renaming this type never strands messages in flight.
// Flow and effects: docs/architecture/integration-events.md, booking.confirmed.
[MessageIdentity("booking.confirmed")]
public sealed record BookingConfirmed(
    Guid BookingId,
    Guid CustomerId,
    Guid SpecialistId,
    Guid ServiceId,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt);
