namespace Csiusa.Booking.Infra.Contracts;

// When a Specialist is taken, in local time.
public sealed record BookedTimeResponse(DateTimeOffset StartsAt, DateTimeOffset EndsAt, Guid SpecialistId);
