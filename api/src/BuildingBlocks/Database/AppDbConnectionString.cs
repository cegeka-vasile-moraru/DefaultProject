using Microsoft.Extensions.Configuration;

namespace Csiusa.Database;

// One database for the whole app: each module keeps its tables in a schema of its own, Wolverine in "wolverine".
public static class AppDbConnectionString
{
    public static string GetAppDbConnectionString(this IConfiguration configuration) =>
        configuration.GetConnectionString("appdb")
            ?? throw new InvalidOperationException("Connection string 'appdb' is missing.");
}
