using Csiusa.Identity.Infra.Api;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Hosting;

namespace Csiusa.Identity.Infra;

public static class IdentityModule
{
    public static IHostApplicationBuilder AddIdentityModule(this IHostApplicationBuilder builder)
    {
        builder.Services.AddIdentityInfra(builder.Configuration);
        return builder;
    }

    public static IEndpointRouteBuilder MapIdentityModule(this IEndpointRouteBuilder app) => app.MapIdentityEndpoints();
}
