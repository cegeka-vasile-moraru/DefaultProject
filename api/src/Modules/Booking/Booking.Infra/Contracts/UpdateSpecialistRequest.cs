namespace Csiusa.Booking.Infra.Contracts;

public sealed record UpdateSpecialistRequest(string Name, IReadOnlyList<Guid> ServiceIds, bool IsActive, bool CancelBookings = false);
