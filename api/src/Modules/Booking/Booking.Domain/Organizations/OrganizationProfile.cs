namespace Csiusa.Booking.Domain.Organizations;

// What the booking pages show of an Organization and how, so all of it is public.
public sealed record OrganizationProfile
{
    public required string Name { get; init; }
    public string? LogoLink { get; init; }
    public string? PrimaryColor { get; init; }
    public string? AccentColor { get; init; }
    public string? Address { get; init; }
    public string? Phone { get; init; }
    public string? Email { get; init; }
    public string? Website { get; init; }

    // Whether a Customer chooses these. If not: a Default Service, and any Specialist who is free.
    public bool ShowsServices { get; init; } = true;
    public bool ShowsSpecialists { get; init; } = true;
}
