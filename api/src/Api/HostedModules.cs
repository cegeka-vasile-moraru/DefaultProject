using Csiusa.Booking.Infra;
using Csiusa.Booking.Infra.DAL;
using Csiusa.Identity.Infra;
using Csiusa.Operations.Infra;
using Wolverine;

namespace Csiusa.Api;

// The modules this host runs: one method each, with everything the host does for that module. Adding a module adds
// its method here and its entry in All (ModuleLayoutTests lists the other steps).
internal static class HostedModules
{
    private static readonly HostedModule[] All = [Identity(), Booking(), Operations()];

    private static HostedModule Identity() => new(
        Add: (opts, _) => opts.AddIdentityModule(),
        Map: app => app.MapIdentityModule());

    private static HostedModule Booking() => new(
        Add: (opts, connectionString) => opts.AddBookingModule(connectionString),
        Map: app => app.MapBookingModule(),
        AddMigrations: services => services.AddMigration<BookingDbContext>());

    private static HostedModule Operations() => new(
        Add: (opts, _) => opts.AddOperationsModule(),
        Map: app => app.MapOperationsModule());

    public static void AddModules(this WebApplicationBuilder builder)
    {
        var connectionString = builder.Configuration.GetConnectionString("appdb")
            ?? throw new InvalidOperationException("Connection string 'appdb' is missing.");

        // On for local dev, tests and docker-compose. Deployed environments should apply migrations
        // as a pipeline step instead (still to decide with the CD pipeline). Before UseWolverine: see DatabaseMigrations.
        if (builder.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
        {
            foreach (var module in All)
            {
                module.AddMigrations?.Invoke(builder.Services);
            }
        }

        builder.Host.UseWolverine(opts =>
        {
            opts.ConfigureMessaging(connectionString);

            foreach (var module in All)
            {
                module.Add(opts, connectionString);
            }
        });
    }

    public static void MapModules(this WebApplication app)
    {
        foreach (var module in All)
        {
            module.Map(app);
        }
    }

    // What the host does for one module: register it with Wolverine (with the database connection string), map its
    // endpoints, and, when Database:MigrateOnStartup is on, register its migrations.
    private sealed record HostedModule(
        Action<WolverineOptions, string> Add,
        Action<WebApplication> Map,
        Action<IServiceCollection>? AddMigrations = null);
}
