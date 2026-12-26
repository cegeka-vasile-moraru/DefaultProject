namespace Csiusa.Booking.Infra.Contracts;

// No end: it follows from the Service's duration. A SpecialistId is required in a confirmed week, unless the
// Organization does not show its Specialists, and refused in one that is not.
public sealed record BookRequest(Guid BookingId, Guid ServiceId, Guid? SpecialistId, DateTimeOffset StartsAt);
