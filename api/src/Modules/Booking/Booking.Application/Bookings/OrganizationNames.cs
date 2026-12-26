namespace Csiusa.Booking.Application.Bookings;

// By id, and also of what was deleted: its Bookings are still announced.
public sealed record OrganizationNames(
    string Organization,
    IReadOnlyDictionary<Guid, string> Services,
    IReadOnlyDictionary<Guid, string> Specialists);
