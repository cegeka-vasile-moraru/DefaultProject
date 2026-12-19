using Csiusa.Admin.Core.Application;
using Csiusa.Admin.Infra.Api;
using Csiusa.Admin.Infra.Email;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Wolverine;

namespace Csiusa.Admin.Infra;

// The module's only entry points: the API host calls AddAdminModule and MapAdminModule.
public static class AdminModule
{
    public static WolverineOptions AddAdminModule(this WolverineOptions opts)
    {
        opts.Services.AddSingleton<IEmailSender, LoggingEmailSender>();

        // Message handlers live in Admin.Core.
        opts.Discovery.IncludeAssembly(typeof(SendBookingConfirmationEmailHandler).Assembly);
        return opts;
    }

    public static IEndpointRouteBuilder MapAdminModule(this IEndpointRouteBuilder app) => app.MapAdminEndpoints();
}
