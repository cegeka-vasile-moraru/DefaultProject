using Csiusa.Booking.Domain.Organizations;
using Microsoft.EntityFrameworkCore;

namespace Csiusa.Booking.Infra.DAL;

public sealed class OrganizationRepository(BookingDbContext db) : IOrganizationRepository
{
    public void Add(Organization organization) => db.Organizations.Add(organization);

    public Task<Organization?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        db.Organizations.FirstOrDefaultAsync(organization => organization.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Organization>> ListActiveAsync(CancellationToken cancellationToken) =>
        await db.Organizations.AsNoTracking()
            .Where(organization => organization.IsActive)
            .OrderBy(organization => organization.Profile.Name)
            .ToListAsync(cancellationToken);
}
