using Csiusa.Operations.Core;
using Csiusa.Operations.Infra.Api;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Hosting;

namespace Csiusa.Operations.Infra;

public static class OperationsModule
{
    public static IHostApplicationBuilder AddOperationsModule(this IHostApplicationBuilder builder)
    {
        builder.Services.AddOperationsCore();
        builder.Services.AddOperationsInfra();
        return builder;
    }

    public static IEndpointRouteBuilder MapOperationsModule(this IEndpointRouteBuilder app) => app.MapOperationsEndpoints().MapAdminEndpoints();
}
