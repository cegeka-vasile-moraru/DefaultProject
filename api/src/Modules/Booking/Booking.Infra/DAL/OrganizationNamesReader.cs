using Csiusa.Booking.Application.Bookings;
using Microsoft.EntityFrameworkCore;

namespace Csiusa.Booking.Infra.DAL;

public sealed class OrganizationNamesReader(BookingDbContext db) : IOrganizationNamesReader
{
    public async Task<OrganizationNames> ReadAsync(Guid organizationId, CancellationToken cancellationToken) => new(
        await db.Organizations.IgnoreQueryFilters()
            .Where(organization => organization.Id == organizationId)
            .Select(organization => organization.Profile.Name)
            .SingleAsync(cancellationToken),
        await db.Services.IgnoreQueryFilters()
            .Where(service => service.OrganizationId == organizationId)
            .ToDictionaryAsync(service => service.Id, service => service.Name, cancellationToken),
        await db.Specialists.IgnoreQueryFilters()
            .Where(specialist => specialist.OrganizationId == organizationId)
            .ToDictionaryAsync(specialist => specialist.Id, specialist => specialist.Name, cancellationToken));
}
