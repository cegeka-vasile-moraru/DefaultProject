using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Csiusa.Database;

// ADR-0008: the host applies every module's EF Core migrations as it starts, in every environment, each in a span of
// its own, so startup work shows in traces with each SQL statement beneath it. A failed migration stops the host. The
// ADR says why the order in Program.cs matters, and what every migration must allow for (rolling deploys, locks).
public static class DatabaseMigrations
{
    internal static readonly ActivitySource ActivitySource = new("Csiusa.Api.Migrations");

    // A module calls this once for every DbContext it owns.
    public static IServiceCollection AddMigration<TContext>(this IServiceCollection services) where TContext : DbContext =>
        services.AddHostedService(provider => new MigrationHostedService<TContext>(
            provider.GetRequiredService<IServiceScopeFactory>(),
            provider.GetRequiredService<ILogger<MigrationHostedService<TContext>>>()));
}

internal sealed partial class MigrationHostedService<TContext>(IServiceScopeFactory scopes,
    ILogger<MigrationHostedService<TContext>> logger) : IHostedService where TContext : DbContext
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var context = typeof(TContext).Name;
        using var activity = DatabaseMigrations.ActivitySource.StartActivity($"migrate {context}");
        activity?.SetTag("db.system.name", "postgresql");

        try
        {
            await using var scope = scopes.CreateAsyncScope();
            LogMigrating(logger, context);
            await scope.ServiceProvider.GetRequiredService<TContext>().Database.MigrateAsync(cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            activity?.AddException(exception).SetStatus(ActivityStatusCode.Error, exception.Message);
            throw;
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    [LoggerMessage(Level = LogLevel.Information, Message = "Applying the migrations of {DbContext}")]
    private static partial void LogMigrating(ILogger logger, string dbContext);
}
