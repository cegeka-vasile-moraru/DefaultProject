namespace Csiusa.Booking.Infra.Contracts;

public sealed record BookingResponse(
    Guid Id,
    Guid OrganizationId,
    string OrganizationName,
    Guid CustomerId,
    Guid ServiceId,
    string ServiceName,
    decimal Price,
    string Currency,
    Guid SpecialistId,
    string SpecialistName,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt);
