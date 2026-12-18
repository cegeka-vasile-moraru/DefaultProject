namespace Csiusa.Booking.Core.Domain.Events;

// Domain event, raised by ConfirmBookingHandler and handled inside the Booking module.
// When another module needs it, publish an integration event from the module's Contracts instead
// (see docs/architecture/module-structure.md).
public sealed record BookingConfirmed(
    Guid BookingId,
    Guid CustomerId,
    Guid SpecialistId,
    Guid ServiceId,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt);
