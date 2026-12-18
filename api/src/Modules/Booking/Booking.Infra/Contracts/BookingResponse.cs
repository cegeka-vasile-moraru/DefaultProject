namespace Csiusa.Booking.Infra.Contracts;

public sealed record BookingResponse(
    Guid Id,
    Guid CustomerId,
    Guid SpecialistId,
    Guid ServiceId,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt)
{
    internal static BookingResponse From(Core.Domain.Booking booking) =>
        new(booking.Id, booking.CustomerId, booking.SpecialistId, booking.ServiceId, booking.StartsAt, booking.EndsAt);
}
