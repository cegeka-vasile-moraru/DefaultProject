using Csiusa.Booking.Domain.Bookings;

namespace Csiusa.Booking.Application.Bookings;

// A Booking to show: with the names behind its ids, also of what was deleted since, and in local time. It has a Specialist
// only once Confirmed: whom a request holds is nobody's business yet (ADR-0012).
public sealed record BookingDetails(
    Guid Id,
    Guid OrganizationId,
    string OrganizationName,
    Guid CustomerId,
    Guid ServiceId,
    string ServiceName,
    decimal Price,
    string Currency,
    BookingStatus Status,
    Guid? SpecialistId,
    string? SpecialistName,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt);
