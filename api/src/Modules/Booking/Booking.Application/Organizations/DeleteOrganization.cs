using Csiusa.Booking.Domain.Organizations;
using ErrorOr;
using Wolverine.Attributes;

namespace Csiusa.Booking.Application.Organizations;

public sealed record DeleteOrganization([property: Audit] Guid OrganizationId);

public static class DeleteOrganizationHandler
{
    public static async Task<ErrorOr<Deleted>> Handle(DeleteOrganization command, IOrganizationRepository organizations,
        CancellationToken cancellationToken)
    {
        if (await organizations.FindAsync(command.OrganizationId, cancellationToken) is not { } organization)
        {
            return OrganizationErrors.NotFound;
        }

        organization.Delete();
        return Result.Deleted;
    }
}
