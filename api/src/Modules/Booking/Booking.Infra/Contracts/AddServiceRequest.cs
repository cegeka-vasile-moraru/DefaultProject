namespace Csiusa.Booking.Infra.Contracts;

public sealed record AddServiceRequest(string Name, decimal Price, int DurationMinutes, bool IsDefault = false);
