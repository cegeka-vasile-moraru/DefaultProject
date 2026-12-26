using Csiusa.Booking.Application.Organizations;
using Csiusa.Booking.Domain.Organizations;
using Csiusa.Booking.Infra.Contracts;
using Csiusa.Http;
using ErrorOr;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Wolverine;

namespace Csiusa.Booking.Infra.Api;

internal static class OrganizationEndpoints
{
    public static void MapOrganizationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/organizations").WithTags("Organizations");

        // For the Manage page, never for a Customer: Organizations can be competitors. Only for a role once there are roles.
        group.MapGet("/", async (IOrganizationRepository organizations, CancellationToken ct) =>
            Results.Ok((await organizations.ListActiveAsync(ct)).Select(organization => organization.ToResponse())))
            .AllowAnonymous();

        // An inactive one too, or nobody could open it to switch it back on.
        group.MapGet("/{organizationId:guid}", async (Guid organizationId, IOrganizationRepository organizations, CancellationToken ct) =>
            await organizations.FindAsync(organizationId, ct) is { } organization
                ? Results.Ok(organization.ToResponse())
                : Results.NotFound())
            .AllowAnonymous();

        group.MapPost("/", async (CreateOrganizationRequest request, IMessageBus bus, CancellationToken ct) =>
        {
            var organizationId = Guid.CreateVersion7();
            var result = await bus.InvokeAsync<ErrorOr<Created>>(new CreateOrganization(organizationId, request.ToProfile()), ct);
            return result.Match(
                _ => Results.Created($"/organizations/{organizationId}", new { organizationId }),
                errors => errors.ToProblem());
        });

        var manage = app.MapManageGroup("").WithTags("Organizations");

        manage.MapPut("/", async (Guid organizationId, UpdateOrganizationRequest request, IMessageBus bus, CancellationToken ct) =>
        {
            var command = new UpdateOrganization(organizationId, request.ToProfile(), request.IsActive, request.CancelBookings);
            var result = await bus.InvokeAsync<ErrorOr<Updated>>(command, ct);
            return result.Match(_ => Results.NoContent(), errors => errors.ToProblemWithBookings());
        });

        manage.MapDelete("/", async (Guid organizationId, bool? cancelBookings, IMessageBus bus, CancellationToken ct) =>
        {
            var result = await bus.InvokeAsync<ErrorOr<Deleted>>(new DeleteOrganization(organizationId, cancelBookings ?? false), ct);
            return result.Match(_ => Results.NoContent(), errors => errors.ToProblemWithBookings());
        });
    }
}
