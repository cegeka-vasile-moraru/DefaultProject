using Csiusa.Booking.Domain.Organizations;
using ErrorOr;
using FluentValidation;
using Wolverine.Attributes;

namespace Csiusa.Booking.Application.Organizations;

public sealed record UpdateOrganization([property: Audit] Guid OrganizationId, OrganizationProfile Profile, bool IsActive);

public sealed class UpdateOrganizationValidator : AbstractValidator<UpdateOrganization>
{
    public UpdateOrganizationValidator() => this.AddProfileRules(command => command.Profile);
}

public static class UpdateOrganizationHandler
{
    public static async Task<ErrorOr<Updated>> Handle(UpdateOrganization command, IOrganizationRepository organizations,
        CancellationToken cancellationToken)
    {
        if (await organizations.FindAsync(command.OrganizationId, cancellationToken) is not { } organization)
        {
            return OrganizationErrors.NotFound;
        }

        organization.Update(command.Profile, command.IsActive);
        return Result.Updated;
    }
}
