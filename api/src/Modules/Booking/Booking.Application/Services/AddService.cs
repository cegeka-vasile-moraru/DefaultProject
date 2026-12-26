using Csiusa.Booking.Domain.Organizations;
using Csiusa.Booking.Domain.Services;
using ErrorOr;
using FluentValidation;
using Wolverine.Attributes;

namespace Csiusa.Booking.Application.Services;

public sealed record AddService(
    Guid OrganizationId,
    [property: Audit] Guid ServiceId,
    string Name,
    decimal Price,
    int DurationMinutes,
    bool IsDefault);

public sealed class AddServiceValidator : AbstractValidator<AddService>
{
    private const int MinutesInADay = 24 * 60;

    public AddServiceValidator()
    {
        RuleFor(command => command.Name).NotEmpty().MaximumLength(200);
        RuleFor(command => command.Price).GreaterThanOrEqualTo(0).PrecisionScale(10, 2, ignoreTrailingZeros: true);
        RuleFor(command => command.DurationMinutes).InclusiveBetween(1, MinutesInADay);
    }
}

public static class AddServiceHandler
{
    public static async Task<ErrorOr<Created>> Handle(AddService command, IOrganizationRepository organizations,
        IServiceRepository services, CancellationToken cancellationToken)
    {
        if (await organizations.FindAsync(command.OrganizationId, cancellationToken) is null)
        {
            return OrganizationErrors.NotFound;
        }

        services.Add(Service.Create(command.ServiceId, command.OrganizationId, command.Name, command.Price,
            command.DurationMinutes, command.IsDefault));
        return Result.Created;
    }
}
