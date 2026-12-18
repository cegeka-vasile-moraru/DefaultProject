using Csiusa.Users.Infra.Api;
using Microsoft.AspNetCore.Routing;
using Wolverine;

namespace Csiusa.Users.Infra;

// The module's only entry points: the API host calls AddUsersModule and MapUsersModule.
public static class UsersModule
{
    // Handlers will live in Users.Core: when it gets its first one, include that assembly in Wolverine discovery here.
    public static WolverineOptions AddUsersModule(this WolverineOptions opts) => opts;

    public static IEndpointRouteBuilder MapUsersModule(this IEndpointRouteBuilder app) => app.MapUsersEndpoints();
}
