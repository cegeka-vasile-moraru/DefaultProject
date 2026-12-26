namespace Csiusa.Booking.Infra.Contracts;

public sealed record OrganizationResponse(
    Guid Id,
    string Name,
    string? LogoLink,
    string? PrimaryColor,
    string? AccentColor,
    string? Address,
    string? Phone,
    string? Email,
    string? Website,
    bool ShowsServices,
    bool ShowsSpecialists,
    bool IsActive);
