namespace Csiusa.Booking.Infra.Contracts;

public sealed record SpecialistHoursResponse(Guid SpecialistId, string Name, IReadOnlyList<HoursRange> Hours);
