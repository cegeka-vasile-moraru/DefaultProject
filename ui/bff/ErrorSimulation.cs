using Microsoft.AspNetCore.RateLimiting;

namespace Csiusa.Bff;

// The errors only the BFF can cause, for the web app's /admin/errors page. The second call within the window is
// refused exactly as a real over-limit client is, without using up that client's own limit. The other one, an API
// that is down, is the "admin-unreachable" route in appsettings.json. Both need the admin role before the
// first deployment (ADR-0008).
internal static class ErrorSimulation
{
    private const string Policy = "simulated";

    public static IServiceCollection AddErrorSimulation(this IServiceCollection services) =>
        services.Configure<RateLimiterOptions>(options => options.AddFixedWindowLimiter(Policy, limiter =>
        {
            limiter.PermitLimit = 1;
            limiter.Window = TimeSpan.FromSeconds(5);
        }));

    public static void MapErrorSimulation(this IEndpointRouteBuilder app) =>
        app.MapGet("/api/operations/admin/errors/too-many-requests", () => Results.NoContent()).RequireRateLimiting(Policy);
}
