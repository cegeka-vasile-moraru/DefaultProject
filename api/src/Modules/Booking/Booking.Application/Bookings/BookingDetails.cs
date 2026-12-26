namespace Csiusa.Booking.Application.Bookings;

// A Booking to show: with the names behind its ids, also of what was deleted since, and in local time.
public sealed record BookingDetails(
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
