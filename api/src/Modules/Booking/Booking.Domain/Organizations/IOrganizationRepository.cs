namespace Csiusa.Booking.Domain.Organizations;

// A deleted Organization is never returned.
public interface IOrganizationRepository
{
    void Add(Organization organization);

    Task<Organization?> FindAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<Organization>> ListActiveAsync(CancellationToken cancellationToken);
}
