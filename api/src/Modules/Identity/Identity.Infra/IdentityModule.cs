using Csiusa.Identity.Infra.Api;
using Microsoft.AspNetCore.Routing;
using Wolverine;

namespace Csiusa.Identity.Infra;

// The module's only entry points: the API host calls AddIdentityModule and MapIdentityModule.
public static class IdentityModule
{
    // Handlers will live in Identity.Core: when it gets its first one, include that assembly in Wolverine discovery here.
    public static WolverineOptions AddIdentityModule(this WolverineOptions opts) => opts;

    public static IEndpointRouteBuilder MapIdentityModule(this IEndpointRouteBuilder app) => app.MapIdentityEndpoints();
}
