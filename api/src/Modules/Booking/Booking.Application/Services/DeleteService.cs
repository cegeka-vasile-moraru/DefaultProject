using Csiusa.Booking.Domain.Services;
using ErrorOr;
using Wolverine.Attributes;

namespace Csiusa.Booking.Application.Services;

public sealed record DeleteService(Guid OrganizationId, [property: Audit] Guid ServiceId);

public static class DeleteServiceHandler
{
    public static async Task<ErrorOr<Deleted>> Handle(DeleteService command, IServiceRepository services,
        CancellationToken cancellationToken)
    {
        if (await services.FindAsync(command.OrganizationId, command.ServiceId, cancellationToken) is not { } service)
        {
            return ServiceErrors.NotFound;
        }

        service.Delete();
        return Result.Deleted;
    }
}
