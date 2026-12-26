using Csiusa.Booking.Domain.Organizations;
using ErrorOr;
using FluentValidation;
using Wolverine.Attributes;

namespace Csiusa.Booking.Application.Organizations;

public sealed record CreateOrganization([property: Audit] Guid OrganizationId, OrganizationProfile Profile);

public sealed class CreateOrganizationValidator : AbstractValidator<CreateOrganization>
{
    public CreateOrganizationValidator() => this.AddProfileRules(command => command.Profile);
}

public static class CreateOrganizationHandler
{
    public static ErrorOr<Created> Handle(CreateOrganization command, IOrganizationRepository organizations)
    {
        organizations.Add(Organization.Create(command.OrganizationId, command.Profile));
        return Result.Created;
    }
}
