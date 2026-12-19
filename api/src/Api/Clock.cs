using Csiusa.Time;

namespace Csiusa.Api;

internal static class Clock
{
    public static void AddClock(this WebApplicationBuilder builder)
    {
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<IDateTimeProvider, DateTimeProvider>();
    }
}
