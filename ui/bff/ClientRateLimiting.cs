using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace Csiusa.Bff;

// The global rate limit. The BFF is the only public entry point (the API sits behind it and sees one
// caller, the BFF), so this is the one place that sees each client. Every request counts against its
// client IP's fixed window: static files, /api/config and everything proxied to the API.
internal static class ClientRateLimiting
{
    public static IServiceCollection AddClientRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        var limits = configuration.GetSection(ClientRateLimits.Section).Get<ClientRateLimits>()
            ?? throw new InvalidOperationException($"Configuration section '{ClientRateLimits.Section}' is missing.");

        return services.AddRateLimiter(options =>
        {
            // Behind a load balancer every client would share its address: forwarded headers must be
            // trusted (UseForwardedHeaders with KnownProxies) before this partitions by the real client.
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = limits.PermitLimit,
                        Window = limits.Window,
                        QueueLimit = 0,
                    }));

            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = (context, _) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    context.HttpContext.Response.Headers.RetryAfter =
                        ((long)Math.Ceiling(retryAfter.TotalSeconds)).ToString(NumberFormatInfo.InvariantInfo);
                }

                return ValueTask.CompletedTask;
            };
        });
    }
}

// appsettings.json, "RateLimiting": how many requests one client IP may make per window.
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes",
    Justification = "Created by the configuration binder.")]
internal sealed class ClientRateLimits
{
    public const string Section = "RateLimiting";

    public int PermitLimit { get; init; }

    public TimeSpan Window { get; init; }
}
