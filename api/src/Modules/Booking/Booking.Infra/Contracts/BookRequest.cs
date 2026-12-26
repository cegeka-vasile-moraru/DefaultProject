namespace Csiusa.Booking.Infra.Contracts;

// No end: it follows from the Service's duration.
public sealed record BookRequest(Guid BookingId, Guid ServiceId, Guid SpecialistId, DateTimeOffset StartsAt);
