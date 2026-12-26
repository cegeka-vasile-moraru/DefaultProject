namespace Csiusa.Booking.Infra.Contracts;

// Status: Requested, Confirmed or Declined. The Specialist is there once it is Confirmed.
public sealed record BookingResponse(
    Guid Id,
    Guid OrganizationId,
    string OrganizationName,
    Guid CustomerId,
    Guid ServiceId,
    string ServiceName,
    decimal Price,
    string Currency,
    string Status,
    Guid? SpecialistId,
    string? SpecialistName,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt);
