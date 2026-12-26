using Csiusa.Booking.Domain.Services;
using ErrorOr;
using FluentValidation;
using Wolverine.Attributes;

namespace Csiusa.Booking.Application.Services;

public sealed record UpdateService(
    Guid OrganizationId,
    [property: Audit] Guid ServiceId,
    string Name,
    bool IsDefault,
    bool IsActive);

public sealed class UpdateServiceValidator : AbstractValidator<UpdateService>
{
    public UpdateServiceValidator() => RuleFor(command => command.Name).NotEmpty().MaximumLength(200);
}

public static class UpdateServiceHandler
{
    public static async Task<ErrorOr<Updated>> Handle(UpdateService command, IServiceRepository services,
        CancellationToken cancellationToken)
    {
        if (await services.FindAsync(command.OrganizationId, command.ServiceId, cancellationToken) is not { } service)
        {
            return ServiceErrors.NotFound;
        }

        service.Update(command.Name, command.IsDefault, command.IsActive);
        return Result.Updated;
    }
}
