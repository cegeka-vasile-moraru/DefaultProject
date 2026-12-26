using Csiusa.Booking.Domain.Specialists;
using ErrorOr;
using Wolverine;
using Wolverine.Attributes;

namespace Csiusa.Booking.Application.Specialists;

public sealed record DeleteSpecialist(Guid OrganizationId, [property: Audit] Guid SpecialistId, bool CancelBookings);

public static class DeleteSpecialistHandler
{
    public static async Task<(ErrorOr<Deleted> Result, OutgoingMessages Messages)> Handle(DeleteSpecialist command,
        ISpecialistRepository specialists,
        SpecialistDeparture departure, CancellationToken cancellationToken)
    {
        if (await specialists.FindAsync(command.OrganizationId, command.SpecialistId, cancellationToken) is not { } specialist)
        {
            return (SpecialistErrors.NotFound, []);
        }

        var settled = await departure.SettleAsync(command.OrganizationId, command.SpecialistId, command.CancelBookings, cancellationToken);
        if (settled.IsError)
        {
            return (settled.Errors, []);
        }

        specialist.Delete();
        return (Result.Deleted, settled.Value);
    }
}
