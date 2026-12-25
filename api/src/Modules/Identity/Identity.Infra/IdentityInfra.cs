using Csiusa.Database;
using Csiusa.Identity.Infra.DAL;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Csiusa.Identity.Infra;

internal static class IdentityInfra
{
    public static IServiceCollection AddIdentityInfra(this IServiceCollection services, IConfiguration configuration) =>
        services.AddIdentityDatabase(configuration.GetAppDbConnectionString());
}
