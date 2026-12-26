using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;

namespace Csiusa.Booking.Infra.Api;

internal static class ManageRoutes
{
    // Everything that runs an Organization. Any signed-in user may call it for now: before the first deployment, the
    // policy that asks for a role in this Organization goes here (ADR-0012).
    public static RouteGroupBuilder MapManageGroup(this IEndpointRouteBuilder app, string route) =>
        app.MapGroup($"/organizations/{{organizationId:guid}}/manage{route}");
}
