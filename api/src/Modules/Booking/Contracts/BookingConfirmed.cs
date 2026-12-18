namespace DefaultProject.Modules.Booking.Contracts;

// Public event: the only Booking type other modules may depend on.
public sealed record BookingConfirmed(
    Guid BookingId,
    Guid CustomerId,
    Guid SpecialistId,
    Guid ServiceId,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt);
