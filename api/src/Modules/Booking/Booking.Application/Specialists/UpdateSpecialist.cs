using Csiusa.Booking.Domain.Services;
using Csiusa.Booking.Domain.Specialists;
using ErrorOr;
using FluentValidation;
using Wolverine;
using Wolverine.Attributes;

namespace Csiusa.Booking.Application.Specialists;

public sealed record UpdateSpecialist(
    Guid OrganizationId,
    [property: Audit] Guid SpecialistId,
    string Name,
    IReadOnlyList<Guid> ServiceIds,
    bool IsActive,
    bool CancelBookings);

public sealed class UpdateSpecialistValidator : AbstractValidator<UpdateSpecialist>
{
    public UpdateSpecialistValidator()
    {
        RuleFor(command => command.Name).NotEmpty().MaximumLength(200);
        RuleFor(command => command.ServiceIds).NotNull();
    }
}

public static class UpdateSpecialistHandler
{
    public static async Task<(ErrorOr<Updated> Result, OutgoingMessages Messages)> Handle(UpdateSpecialist command,
        IServiceRepository services,
        ISpecialistRepository specialists, SpecialistDeparture departure, CancellationToken cancellationToken)
    {
        if (await specialists.FindAsync(command.OrganizationId, command.SpecialistId, cancellationToken) is not { } specialist)
        {
            return (SpecialistErrors.NotFound, []);
        }

        // Those they already perform are not checked again: one of them may have been deleted since.
        var offered = await services.ListAsync(command.OrganizationId, cancellationToken);
        if (command.ServiceIds.Except(specialist.ServiceIds).Except(offered.Select(service => service.Id)).Any())
        {
            return (SpecialistErrors.UnknownService, []);
        }

        OutgoingMessages messages = [];
        if (!command.IsActive)
        {
            var settled = await departure.SettleAsync(command.OrganizationId, command.SpecialistId, command.CancelBookings, cancellationToken);
            if (settled.IsError)
            {
                return (settled.Errors, []);
            }

            messages = settled.Value;
        }

        specialist.Update(command.Name, command.ServiceIds, command.IsActive);
        return (Result.Updated, messages);
    }
}
