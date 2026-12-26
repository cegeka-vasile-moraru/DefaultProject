namespace Csiusa.Booking.Infra.Contracts;

public sealed record ServiceResponse(
    Guid Id,
    string Name,
    decimal Price,
    string Currency,
    int DurationMinutes,
    bool IsDefault,
    bool IsActive);
