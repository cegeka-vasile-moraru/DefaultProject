namespace Csiusa.Booking.Infra.Contracts;

public sealed record SpecialistResponse(Guid Id, string Name, IReadOnlyList<Guid> ServiceIds, bool IsActive);
