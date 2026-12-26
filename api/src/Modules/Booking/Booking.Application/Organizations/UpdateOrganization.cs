using Csiusa.Booking.Domain.Organizations;
using ErrorOr;
using FluentValidation;
using Wolverine.Attributes;

namespace Csiusa.Booking.Application.Organizations;

public sealed record UpdateOrganization([property: Audit] Guid OrganizationId, OrganizationProfile Profile, bool IsActive, bool CancelBookings);

public sealed class UpdateOrganizationValidator : AbstractValidator<UpdateOrganization>
{
    public UpdateOrganizationValidator() => this.AddProfileRules(command => command.Profile);
}

public static class UpdateOrganizationHandler
{
    public static async Task<ErrorOr<Updated>> Handle(UpdateOrganization command, IOrganizationRepository organizations,
        OrganizationClosing closing, CancellationToken cancellationToken)
    {
        if (await organizations.FindAsync(command.OrganizationId, cancellationToken) is not { } organization)
        {
            return OrganizationErrors.NotFound;
        }

        if (!command.IsActive)
        {
            var settled = await closing.SettleAsync(command.OrganizationId, command.CancelBookings, cancellationToken);
            if (settled.IsError)
            {
                return settled.Errors;
            }
        }

        organization.Update(command.Profile, command.IsActive);
        return Result.Updated;
    }
}
