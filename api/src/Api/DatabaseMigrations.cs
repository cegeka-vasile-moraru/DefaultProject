using System.Diagnostics;
using Microsoft.EntityFrameworkCore;

namespace Csiusa.Api;

// Database:MigrateOnStartup applies a module's EF Core migrations as the host starts, in a span of its own, so
// startup work shows in traces with each SQL statement beneath it. Registered after AddServiceDefaults and before
// UseWolverine: hosted services start in that order, so tracing is already on and no handler runs on an old schema.
internal static class DatabaseMigrations
{
    internal const string ActivitySourceName = "Csiusa.Api.Migrations";

    internal static readonly ActivitySource ActivitySource = new(ActivitySourceName);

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
