using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Csiusa.Operations.Infra.Api;

internal static class OperationsEndpoints
{
    public static IEndpointRouteBuilder MapOperationsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/operations").WithTags("Operations");
        group.MapGet("/", () => Results.Ok(new { module = "Operations" }));
        return app;
    }
}
