namespace Csiusa.Booking.Infra.Contracts;

// A possible start, in local time. One of the SpecialistIds must be chosen; without any, the Booking is made without one.
public sealed record FreeTimeResponse(DateTimeOffset StartsAt, IReadOnlyList<Guid> SpecialistIds);
