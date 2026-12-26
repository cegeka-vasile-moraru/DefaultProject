using Csiusa.Booking.Domain.Organizations;
using Csiusa.Booking.Domain.Services;
using Csiusa.Booking.Domain.Specialists;
using ErrorOr;
using FluentValidation;
using Wolverine.Attributes;

namespace Csiusa.Booking.Application.Specialists;

public sealed record AddSpecialist(
    Guid OrganizationId,
    [property: Audit] Guid SpecialistId,
    string Name,
    IReadOnlyList<Guid> ServiceIds);

public sealed class AddSpecialistValidator : AbstractValidator<AddSpecialist>
{
    public AddSpecialistValidator()
    {
        RuleFor(command => command.Name).NotEmpty().MaximumLength(200);
        RuleFor(command => command.ServiceIds).NotNull();
    }
}

public static class AddSpecialistHandler
{
    public static async Task<ErrorOr<Created>> Handle(AddSpecialist command, IOrganizationRepository organizations,
        IServiceRepository services, ISpecialistRepository specialists, CancellationToken cancellationToken)
    {
        if (await organizations.FindAsync(command.OrganizationId, cancellationToken) is null)
        {
            return OrganizationErrors.NotFound;
        }

        var offered = await services.ListAsync(command.OrganizationId, cancellationToken);
        if (command.ServiceIds.Except(offered.Select(service => service.Id)).Any())
        {
            return SpecialistErrors.UnknownService;
        }

        specialists.Add(Specialist.Create(command.SpecialistId, command.OrganizationId, command.Name, command.ServiceIds));
        return Result.Created;
    }
}
