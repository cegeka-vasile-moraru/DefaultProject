using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Csiusa.ServiceDefaults;

public static class ValidatedOptions
{
    // The one way to register settings, in the API, its modules and the BFF.
    public static void AddValidatedOptions<TOptions>(this IServiceCollection services, IConfigurationSection section)
        where TOptions : class, new() =>
        services.AddOptions<TOptions>()
            .Bind(section)
            .ValidateDataAnnotations()
            .ValidateOnStart();
}
