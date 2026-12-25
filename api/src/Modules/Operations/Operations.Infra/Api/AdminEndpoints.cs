using System.Diagnostics;
using Csiusa.Database;
using Csiusa.Http;
using Csiusa.Operations.Infra.Contracts;
using Csiusa.Operations.Infra.DAL;
using ErrorOr;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Wolverine;

namespace Csiusa.Operations.Infra.Api;

// Checks a running system, in every environment: its health, and what each kind of error looks like in the browser,
// the logs and the traces. Open to everyone for now: before the first deployment this group must require the admin role,
// not only a sign-in (ADR-0008).
internal static class AdminEndpoints
{
    private static readonly TimeSpan SlowRequest = TimeSpan.FromSeconds(30);

    public static IEndpointRouteBuilder MapAdminEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/operations/admin").WithTags("Admin").AllowAnonymous();

        group.MapGet("/health", async (HealthCheckService health, CancellationToken ct) =>
        {
            var report = await health.CheckHealthAsync(ct);
            return Results.Json(ToResponse(report), statusCode: report.Status == HealthStatus.Unhealthy
                ? StatusCodes.Status503ServiceUnavailable
                : StatusCodes.Status200OK);
        });

        group.MapPost("/errors", async (SimulateErrorRequest request, IMessageBus bus, CancellationToken ct) =>
        {
            var result = await bus.InvokeAsync<ErrorOr<Created>>(request.ToCommand(), ct);
            return result.Match(
                _ => Results.Accepted(value: new { TraceId = Activity.Current?.Id }),
                errors => errors.ToProblem());
        });

        group.MapGet("/errors/exception", IResult () =>
            throw new InvalidOperationException("Simulated exception in an endpoint."));

        group.MapGet("/errors/database", async (IConfiguration configuration, CancellationToken ct) =>
        {
            await FailingQuery.RunAsync(configuration.GetAppDbConnectionString(), ct);
            return Results.NoContent();
        });

        group.MapGet("/errors/slow", async (CancellationToken ct) =>
        {
            await Task.Delay(SlowRequest, ct);
            return Results.NoContent();
        });

        return app;
    }

    // Names and statuses only: a failed check's message can carry a host name or a connection string.
    private static HealthResponse ToResponse(HealthReport report) => new(
        report.Status.ToString(),
        [.. report.Entries
            .OrderBy(entry => entry.Key, StringComparer.Ordinal)
            .Select(entry => new HealthCheckResponse(entry.Key, entry.Value.Status.ToString()))]);
}
