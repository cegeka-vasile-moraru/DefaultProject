namespace Csiusa.Booking.Infra.Contracts;

// Local time.
public sealed record HoursRange(DateOnly Date, TimeOnly From, TimeOnly To);
