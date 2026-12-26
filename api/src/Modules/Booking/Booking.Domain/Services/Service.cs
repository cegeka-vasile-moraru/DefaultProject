using Csiusa.Booking.Domain.Bookings;
using Csiusa.DomainModel;

namespace Csiusa.Booking.Domain.Services;

public sealed class Service : AggregateRoot
{
    private Service() { }

    public Guid OrganizationId { get; private set; }
    public string Name { get; private set; } = string.Empty;

    // Neither ever changes, so a Booking needs only the Service's id to know what it cost and how long it takes. A new
    // price is a new Service, and the old one becomes inactive (ADR-0012).
    public decimal Price { get; private set; }
    public int DurationMinutes { get; private set; }

    public TimeSpan Duration => TimeSpan.FromMinutes(DurationMinutes);

    public bool IsDefault { get; private set; }
    public bool IsActive { get; private set; }
    public bool IsDeleted { get; private set; }

    public static Service Create(Guid id, Guid organizationId, string name, decimal price, int durationMinutes, bool isDefault) =>
        new()
        {
            Id = id,
            OrganizationId = organizationId,
            Name = name,
            Price = price,
            DurationMinutes = durationMinutes,
            IsDefault = isDefault,
            IsActive = true,
        };

    public TimeSlot TimeSlotFrom(DateTimeOffset startsAt) => new(startsAt, startsAt + Duration);

    public void Update(string name, bool isDefault, bool isActive)
    {
        Name = name;
        IsDefault = isDefault;
        IsActive = isActive;
    }

    public void Delete() => IsDeleted = true;
}
