using Csiusa.Operations.Core.Admin;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Wolverine;

namespace Csiusa.Operations.Core;

public static class OperationsCore
{
    public static IServiceCollection AddOperationsCore(this IServiceCollection services)
    {
        services.ConfigureWolverine(opts => opts.Discovery.IncludeAssembly(typeof(OperationsCore).Assembly));
        services.AddScoped<IValidator<SimulateError>, SimulateErrorValidator>();
        return services;
    }
}
