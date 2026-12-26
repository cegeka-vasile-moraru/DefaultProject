namespace Csiusa.Booking.Domain.WorkWeeks;

// One range of a Specialist's Availability, in local time, within one day.
public sealed record AvailableHours(Guid SpecialistId, DateOnly Date, TimeOnly From, TimeOnly To);
