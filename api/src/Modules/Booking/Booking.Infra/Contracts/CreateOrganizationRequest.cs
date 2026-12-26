namespace Csiusa.Booking.Infra.Contracts;

public sealed record CreateOrganizationRequest(
    string Name,
    string? LogoLink = null,
    string? PrimaryColor = null,
    string? AccentColor = null,
    string? Address = null,
    string? Phone = null,
    string? Email = null,
    string? Website = null,
    bool ShowsServices = true,
    bool ShowsSpecialists = true);
