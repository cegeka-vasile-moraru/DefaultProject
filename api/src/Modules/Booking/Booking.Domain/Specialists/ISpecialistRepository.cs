namespace Csiusa.Booking.Domain.Specialists;

// A deleted Specialist is never returned, nor one of another or a deleted Organization.
public interface ISpecialistRepository
{
    void Add(Specialist specialist);

    Task<Specialist?> FindAsync(Guid organizationId, Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<Specialist>> ListAsync(Guid organizationId, CancellationToken cancellationToken);
}
