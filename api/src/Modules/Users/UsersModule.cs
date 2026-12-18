using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Wolverine;

namespace DefaultProject.Modules.Users;

// Empty module shell: registration and routing seam only. Behaviour arrives with its first ticket.
public static class UsersModule
{
    public static WolverineOptions AddUsersModule(this WolverineOptions opts)
    {
        opts.Discovery.IncludeAssembly(typeof(UsersModule).Assembly);
        return opts;
    }

    public static IEndpointRouteBuilder MapUsersModule(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/users").WithTags("Users");
        group.MapGet("/", () => Results.Ok(new { module = "Users" }));
        return app;
    }
}
