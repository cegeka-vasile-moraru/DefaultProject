using Csiusa.Admin.Infra.Api;
using Microsoft.AspNetCore.Routing;
using Wolverine;

namespace Csiusa.Admin.Infra;

// The module's only entry points: the API host calls AddAdminModule and MapAdminModule.
public static class AdminModule
{
    // Handlers will live in Admin.Core: when it gets its first one, include that assembly in Wolverine discovery here.
    public static WolverineOptions AddAdminModule(this WolverineOptions opts) => opts;

    public static IEndpointRouteBuilder MapAdminModule(this IEndpointRouteBuilder app) => app.MapAdminEndpoints();
}
