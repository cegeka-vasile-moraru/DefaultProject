namespace Csiusa.Booking.Infra.Contracts;

// No price and no duration: a Service keeps both for good, and a new price is a new Service.
public sealed record UpdateServiceRequest(string Name, bool IsDefault, bool IsActive);
