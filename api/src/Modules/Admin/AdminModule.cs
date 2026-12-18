using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Wolverine;

namespace DefaultProject.Modules.Admin;

// Empty module shell: registration and routing seam only. Behaviour arrives with its first ticket.
public static class AdminModule
{
    public static WolverineOptions AddAdminModule(this WolverineOptions opts)
    {
        opts.Discovery.IncludeAssembly(typeof(AdminModule).Assembly);
        return opts;
    }

    public static IEndpointRouteBuilder MapAdminModule(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/admin").WithTags("Admin");
        group.MapGet("/", () => Results.Ok(new { module = "Admin" }));
        return app;
    }
}
