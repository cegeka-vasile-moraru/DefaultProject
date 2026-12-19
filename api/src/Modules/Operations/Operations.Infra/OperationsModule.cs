using Csiusa.Operations.Core.Application;
using Csiusa.Operations.Infra.Api;
using Csiusa.Operations.Infra.Email;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Wolverine;

namespace Csiusa.Operations.Infra;

// The module's only entry points: the API host calls AddOperationsModule and MapOperationsModule.
public static class OperationsModule
{
    public static WolverineOptions AddOperationsModule(this WolverineOptions opts)
    {
        opts.Services.AddSingleton<IEmailSender, LoggingEmailSender>();

        // Message handlers live in Operations.Core.
        opts.Discovery.IncludeAssembly(typeof(SendBookingConfirmationEmailHandler).Assembly);
        return opts;
    }

    public static IEndpointRouteBuilder MapOperationsModule(this IEndpointRouteBuilder app) => app.MapOperationsEndpoints();
}
