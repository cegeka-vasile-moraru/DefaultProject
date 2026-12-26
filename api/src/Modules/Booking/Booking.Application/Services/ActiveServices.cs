using Csiusa.Booking.Domain.Organizations;
using Csiusa.Booking.Domain.Services;
using ErrorOr;

namespace Csiusa.Booking.Application.Services;

// What a Customer can book: an active Service of an active Organization.
public sealed class ActiveServices(IOrganizationRepository organizations, IServiceRepository services)
{
    public async Task<ErrorOr<Service>> FindAsync(Guid organizationId, Guid serviceId, CancellationToken cancellationToken)
    {
        if (await organizations.FindAsync(organizationId, cancellationToken) is not { } organization)
        {
            return OrganizationErrors.NotFound;
        }

        if (!organization.IsActive)
        {
            return OrganizationErrors.Inactive;
        }

        return await services.FindAsync(organizationId, serviceId, cancellationToken) is { IsActive: true } service
            ? service
            : ServiceErrors.NotFound;
    }
}
