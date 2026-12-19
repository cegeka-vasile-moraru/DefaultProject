using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Microsoft.Extensions.Hosting;

// The body of /health: each check by name with its status. Never a failed check's description: it is the
// exception's message, which can carry a host name or a connection string.
internal static class HealthReportWriter
{
    public static Task WriteAsync(HttpContext context, HealthReport report)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(report);

        var checks = report.Entries
            .OrderBy(entry => entry.Key, StringComparer.Ordinal)
            .Select(entry => new Check(entry.Key, entry.Value.Status.ToString(), Milliseconds(entry.Value.Duration)));

        return context.Response.WriteAsJsonAsync(
            new Body(report.Status.ToString(), Milliseconds(report.TotalDuration), [.. checks]),
            context.RequestAborted);
    }

    private static double Milliseconds(TimeSpan duration) => Math.Round(duration.TotalMilliseconds, 1);

    private sealed record Body(string Status, double DurationMs, IReadOnlyList<Check> Checks);

    private sealed record Check(string Name, string Status, double DurationMs);
}
