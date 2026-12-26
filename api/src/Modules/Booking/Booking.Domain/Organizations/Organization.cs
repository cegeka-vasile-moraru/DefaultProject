using Csiusa.DomainModel;

namespace Csiusa.Booking.Domain.Organizations;

public sealed class Organization : AggregateRoot
{
    private Organization() { }

    public OrganizationProfile Profile { get; private set; } = null!;

    // Inactive: not bookable, and can be switched back on. Deleted: gone for good, but its past Bookings still name it.
    public bool IsActive { get; private set; }
    public bool IsDeleted { get; private set; }

    public static Organization Create(Guid id, OrganizationProfile profile) =>
        new() { Id = id, Profile = profile, IsActive = true };

    public void Update(OrganizationProfile profile, bool isActive)
    {
        Profile = profile;
        IsActive = isActive;
    }

    public void Delete() => IsDeleted = true;
}
