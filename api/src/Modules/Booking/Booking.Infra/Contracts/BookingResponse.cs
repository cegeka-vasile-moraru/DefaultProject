namespace Csiusa.Booking.Infra.Contracts;

public sealed record BookingResponse(
    Guid Id,
    Guid CustomerId,
    Guid SpecialistId,
    Guid ServiceId,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt);
