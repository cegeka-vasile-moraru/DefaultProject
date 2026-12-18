namespace Csiusa.Booking.Infra.Contracts;

public sealed record ConfirmBookingRequest(
    Guid BookingId,
    Guid CustomerId,
    Guid SpecialistId,
    Guid ServiceId,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt);
