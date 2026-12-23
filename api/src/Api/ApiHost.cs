using Csiusa.ServiceDefaults;

namespace Csiusa.Api;

// What the API host sets up before any module. Hosted services start in the order they are registered, so Program.cs
// calls AddApi (tracing) first, then the modules (their migrations), then AddMessaging (Wolverine): the migrations are
// traced, and no handler runs on an old schema.
internal static class ApiHost
{
    public static void AddApi(this WebApplicationBuilder builder)
    {
        builder.AddServiceDefaults();
        builder.AddHttp();
        builder.AddClock();
    }
}
