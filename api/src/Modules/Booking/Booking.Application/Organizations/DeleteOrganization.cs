using Csiusa.Booking.Domain.Organizations;
using ErrorOr;
using Wolverine;
using Wolverine.Attributes;

namespace Csiusa.Booking.Application.Organizations;

public sealed record DeleteOrganization([property: Audit] Guid OrganizationId, bool CancelBookings);

public static class DeleteOrganizationHandler
{
    public static async Task<(ErrorOr<Deleted> Result, OutgoingMessages Messages)> Handle(DeleteOrganization command,
        IOrganizationRepository organizations,
        OrganizationClosing closing, CancellationToken cancellationToken)
    {
        if (await organizations.FindAsync(command.OrganizationId, cancellationToken) is not { } organization)
        {
            return (OrganizationErrors.NotFound, []);
        }

        var settled = await closing.SettleAsync(command.OrganizationId, command.CancelBookings, cancellationToken);
        if (settled.IsError)
        {
            return (settled.Errors, []);
        }

        organization.Delete();
        return (Result.Deleted, settled.Value);
    }
}
