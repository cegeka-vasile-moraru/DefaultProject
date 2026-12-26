using Csiusa.DomainModel;

namespace Csiusa.Booking.Domain.Specialists;

public sealed class Specialist : AggregateRoot
{
    private Specialist() { }

    public Guid OrganizationId { get; private set; }
    public string Name { get; private set; } = string.Empty;

    // The Services they perform. One deleted since stays listed here: its Bookings remain.
    public IReadOnlyList<Guid> ServiceIds { get; private set; } = [];

    public bool IsActive { get; private set; }
    public bool IsDeleted { get; private set; }

    public bool CanPerform(Guid serviceId) => IsActive && ServiceIds.Contains(serviceId);

    public static Specialist Create(Guid id, Guid organizationId, string name, IEnumerable<Guid> serviceIds) =>
        new() { Id = id, OrganizationId = organizationId, Name = name, ServiceIds = [.. serviceIds.Distinct()], IsActive = true };

    public void Update(string name, IEnumerable<Guid> serviceIds, bool isActive)
    {
        Name = name;
        ServiceIds = [.. serviceIds.Distinct()];
        IsActive = isActive;
    }

    public void Delete() => IsDeleted = true;
}
