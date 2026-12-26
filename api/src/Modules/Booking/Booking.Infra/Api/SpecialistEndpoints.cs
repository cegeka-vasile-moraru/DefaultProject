using Csiusa.Booking.Application.Specialists;
using Csiusa.Booking.Domain.Organizations;
using Csiusa.Booking.Domain.Specialists;
using Csiusa.Booking.Infra.Contracts;
using Csiusa.Http;
using ErrorOr;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Wolverine;

namespace Csiusa.Booking.Infra.Api;

internal static class SpecialistEndpoints
{
    public static void MapSpecialistEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGroup("/organizations/{organizationId:guid}/specialists").WithTags("Specialists").AllowAnonymous()
            .MapGet("/", (Guid organizationId, IOrganizationRepository organizations, ISpecialistRepository specialists,
                CancellationToken ct) =>
                ListAsync(organizationId, specialist => specialist.IsActive, organizations, specialists, ct));

        var manage = app.MapManageGroup("/specialists").WithTags("Specialists");

        manage.MapGet("/", (Guid organizationId, IOrganizationRepository organizations, ISpecialistRepository specialists,
            CancellationToken ct) => ListAsync(organizationId, _ => true, organizations, specialists, ct));

        manage.MapPost("/", async (Guid organizationId, AddSpecialistRequest request, IMessageBus bus, CancellationToken ct) =>
        {
            var specialistId = Guid.CreateVersion7();
            var result = await bus.InvokeAsync<ErrorOr<Created>>(request.ToCommand(organizationId, specialistId), ct);
            return result.Match(
                _ => Results.Created($"/organizations/{organizationId}/manage/specialists/{specialistId}", new { specialistId }),
                errors => errors.ToProblem());
        });

        manage.MapPut("/{specialistId:guid}", async (Guid organizationId, Guid specialistId, UpdateSpecialistRequest request,
            IMessageBus bus, CancellationToken ct) =>
        {
            var result = await bus.InvokeAsync<ErrorOr<Updated>>(request.ToCommand(organizationId, specialistId), ct);
            return result.Match(_ => Results.NoContent(), errors => errors.ToProblemWithBookings());
        });

        manage.MapDelete("/{specialistId:guid}", async (Guid organizationId, Guid specialistId, bool? cancelBookings,
            IMessageBus bus, CancellationToken ct) =>
        {
            var command = new DeleteSpecialist(organizationId, specialistId, cancelBookings ?? false);
            var result = await bus.InvokeAsync<ErrorOr<Deleted>>(command, ct);
            return result.Match(_ => Results.NoContent(), errors => errors.ToProblemWithBookings());
        });
    }

    private static async Task<IResult> ListAsync(Guid organizationId, Func<Specialist, bool> isListed,
        IOrganizationRepository organizations, ISpecialistRepository specialists, CancellationToken ct) =>
        await organizations.FindAsync(organizationId, ct) is null
            ? Results.NotFound()
            : Results.Ok((await specialists.ListAsync(organizationId, ct))
                .Where(isListed)
                .Select(specialist => specialist.ToResponse()));
}
