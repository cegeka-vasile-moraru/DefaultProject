namespace Csiusa.Booking.Infra.Contracts;

public sealed record UpdateOrganizationRequest(
    string Name,
    bool IsActive,
    string? LogoLink = null,
    string? PrimaryColor = null,
    string? AccentColor = null,
    string? Address = null,
    string? Phone = null,
    string? Email = null,
    string? Website = null,
    bool ShowsServices = true,
    bool ShowsSpecialists = true,
    bool CancelBookings = false);
