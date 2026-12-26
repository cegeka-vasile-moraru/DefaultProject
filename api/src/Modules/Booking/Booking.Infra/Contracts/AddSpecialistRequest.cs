namespace Csiusa.Booking.Infra.Contracts;

public sealed record AddSpecialistRequest(string Name, IReadOnlyList<Guid> ServiceIds);
