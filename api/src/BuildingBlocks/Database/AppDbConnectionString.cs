using Microsoft.Extensions.Configuration;

namespace Csiusa.Database;

public static class AppDbConnectionString
{
    public static string GetAppDbConnectionString(this IConfiguration configuration) =>
        configuration.GetConnectionString("appdb")
            ?? throw new InvalidOperationException("Connection string 'appdb' is missing.");
}
