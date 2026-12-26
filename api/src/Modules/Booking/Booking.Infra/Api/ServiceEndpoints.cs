using Csiusa.Booking.Application.Services;
using Csiusa.Booking.Domain.Organizations;
using Csiusa.Booking.Domain.Services;
using Csiusa.Booking.Infra.Contracts;
using Csiusa.Booking.Infra.Market;
using Csiusa.Http;
using ErrorOr;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;
using Wolverine;

namespace Csiusa.Booking.Infra.Api;

internal static class ServiceEndpoints
{
    public static void MapServiceEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGroup("/organizations/{organizationId:guid}/services").WithTags("Services").AllowAnonymous()
            .MapGet("/", (Guid organizationId, IOrganizationRepository organizations, IServiceRepository services,
                IOptions<MarketOptions> market, CancellationToken ct) =>
                ListAsync(organizationId, service => service.IsActive, organizations, services, market, ct));

        var manage = app.MapManageGroup("/services").WithTags("Services");

        manage.MapGet("/", (Guid organizationId, IOrganizationRepository organizations, IServiceRepository services,
            IOptions<MarketOptions> market, CancellationToken ct) =>
            ListAsync(organizationId, _ => true, organizations, services, market, ct));

        manage.MapPost("/", async (Guid organizationId, AddServiceRequest request, IMessageBus bus, CancellationToken ct) =>
        {
            var serviceId = Guid.CreateVersion7();
            var result = await bus.InvokeAsync<ErrorOr<Created>>(request.ToCommand(organizationId, serviceId), ct);
            return result.Match(
                _ => Results.Created($"/organizations/{organizationId}/manage/services/{serviceId}", new { serviceId }),
                errors => errors.ToProblem());
        });

        manage.MapPut("/{serviceId:guid}", async (Guid organizationId, Guid serviceId, UpdateServiceRequest request,
            IMessageBus bus, CancellationToken ct) =>
        {
            var result = await bus.InvokeAsync<ErrorOr<Updated>>(request.ToCommand(organizationId, serviceId), ct);
            return result.Match(_ => Results.NoContent(), errors => errors.ToProblem());
        });

        manage.MapDelete("/{serviceId:guid}", async (Guid organizationId, Guid serviceId, IMessageBus bus, CancellationToken ct) =>
        {
            var result = await bus.InvokeAsync<ErrorOr<Deleted>>(new DeleteService(organizationId, serviceId), ct);
            return result.Match(_ => Results.NoContent(), errors => errors.ToProblem());
        });
    }

    private static async Task<IResult> ListAsync(Guid organizationId, Func<Service, bool> isListed,
        IOrganizationRepository organizations, IServiceRepository services, IOptions<MarketOptions> market, CancellationToken ct) =>
        await organizations.FindAsync(organizationId, ct) is null
            ? Results.NotFound()
            : Results.Ok((await services.ListAsync(organizationId, ct))
                .Where(isListed)
                .Select(service => service.ToResponse(market.Value.Currency)));
}
