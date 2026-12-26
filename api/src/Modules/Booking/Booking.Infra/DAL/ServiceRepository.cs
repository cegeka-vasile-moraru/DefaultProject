using Csiusa.Booking.Domain.Services;
using Microsoft.EntityFrameworkCore;

namespace Csiusa.Booking.Infra.DAL;

public sealed class ServiceRepository(BookingDbContext db) : IServiceRepository
{
    public void Add(Service service) => db.Services.Add(service);

    public Task<Service?> FindAsync(Guid organizationId, Guid id, CancellationToken cancellationToken) =>
        InOrganization(organizationId).FirstOrDefaultAsync(service => service.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Service>> ListAsync(Guid organizationId, CancellationToken cancellationToken) =>
        await InOrganization(organizationId).AsNoTracking()
            .OrderBy(service => service.Name)
            .ToListAsync(cancellationToken);

    private IQueryable<Service> InOrganization(Guid organizationId) => db.Services
        .Where(service => service.OrganizationId == organizationId && db.Organizations.Any(organization => organization.Id == organizationId));
}
