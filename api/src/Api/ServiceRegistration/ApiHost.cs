using Csiusa.ServiceDefaults;

namespace Csiusa.Api.ServiceRegistration;

internal static class ApiHost
{
    public static void AddApi(this WebApplicationBuilder builder)
    {
        builder.AddServiceDefaults();
        builder.AddHttp();
        builder.AddTokenAuthentication();
        builder.AddClock();
    }
}
