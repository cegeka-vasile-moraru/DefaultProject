namespace Csiusa.Booking.Domain.Services;

// A deleted Service is never returned, nor one of another or a deleted Organization.
public interface IServiceRepository
{
    void Add(Service service);

    Task<Service?> FindAsync(Guid organizationId, Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<Service>> ListAsync(Guid organizationId, CancellationToken cancellationToken);
}
