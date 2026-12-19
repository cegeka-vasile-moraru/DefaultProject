namespace Csiusa.Api;

internal static class Database
{
    // Returns the connection string of the database the modules and Wolverine share. addMigrations registers each
    // module's DbContext migrations (AddMigration<TContext>), only when Database:MigrateOnStartup is on: local dev,
    // tests and docker-compose. Deployed environments should apply migrations as a pipeline step instead (still to
    // decide with the CD pipeline). Call it before AddMessaging: see DatabaseMigrations.
    public static string AddDatabase(this WebApplicationBuilder builder, Action<IServiceCollection> addMigrations)
    {
        var connectionString = builder.Configuration.GetConnectionString("appdb")
            ?? throw new InvalidOperationException("Connection string 'appdb' is missing.");

        if (builder.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
        {
            addMigrations(builder.Services);
        }

        return connectionString;
    }
}
