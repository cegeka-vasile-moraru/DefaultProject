using Csiusa.Booking.Domain.Specialists;
using ErrorOr;
using Wolverine.Attributes;

namespace Csiusa.Booking.Application.Specialists;

public sealed record DeleteSpecialist(Guid OrganizationId, [property: Audit] Guid SpecialistId);

public static class DeleteSpecialistHandler
{
    public static async Task<ErrorOr<Deleted>> Handle(DeleteSpecialist command, ISpecialistRepository specialists,
        CancellationToken cancellationToken)
    {
        if (await specialists.FindAsync(command.OrganizationId, command.SpecialistId, cancellationToken) is not { } specialist)
        {
            return SpecialistErrors.NotFound;
        }

        specialist.Delete();
        return Result.Deleted;
    }
}
