using Csiusa.Booking.Domain.Specialists;
using Microsoft.EntityFrameworkCore;

namespace Csiusa.Booking.Infra.DAL;

public sealed class SpecialistRepository(BookingDbContext db) : ISpecialistRepository
{
    public void Add(Specialist specialist) => db.Specialists.Add(specialist);

    public Task<Specialist?> FindAsync(Guid organizationId, Guid id, CancellationToken cancellationToken) =>
        InOrganization(organizationId).FirstOrDefaultAsync(specialist => specialist.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Specialist>> ListAsync(Guid organizationId, CancellationToken cancellationToken) =>
        await InOrganization(organizationId).AsNoTracking()
            .OrderBy(specialist => specialist.Name)
            .ToListAsync(cancellationToken);

    private IQueryable<Specialist> InOrganization(Guid organizationId) => db.Specialists
        .Where(specialist => specialist.OrganizationId == organizationId && db.Organizations.Any(organization => organization.Id == organizationId));
}
