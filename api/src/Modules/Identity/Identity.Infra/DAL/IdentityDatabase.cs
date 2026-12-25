using Csiusa.Database;
using Csiusa.Identity.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Csiusa.Identity.Infra.DAL;

internal static class IdentityDatabase
{
    // Without Wolverine's integration, unlike Booking: no handler uses this DbContext, so it has no Outbox to share.
    public static IServiceCollection AddIdentityDatabase(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<IdentityDbContext>(o =>
            o.UseNpgsql(connectionString,
                npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", IdentityDbContext.Schema)));

        services.AddMigration<IdentityDbContext>();

        services.AddHealthChecks().AddDbContextCheck<IdentityDbContext>();

        services.AddScoped<ICustomerDirectory, CustomerDirectory>();
        return services;
    }
}
