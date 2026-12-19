using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace Csiusa.Api.Tests;

// What a developer reaches for while the API runs in Development: the API explorer, /health and /alive.
public sealed class DevelopmentToolsTests(ApiFactory factory) : ApiTest(factory)
{
    [Fact]
    public async Task The_OpenAPI_document_lists_the_module_endpoints()
    {
        var document = await Factory.CreateClient().GetStringAsync("/openapi/v1.json");

        Assert.Contains("\"/bookings\"", document, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Scalar_serves_the_API_explorer()
    {
        var response = await Factory.CreateClient().GetAsync("/scalar");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
    }

    // ADR-0008: "each module registers checks for what it owns". A module's database is one of
    // them, so every module DbContext has a check, named after it, and it passes against the test database.
    [Fact]
    public async Task Every_module_database_has_a_passing_health_check()
    {
        var dbContexts = AppDomain.CurrentDomain.GetAssemblies()
            .Where(assembly => assembly.GetName().Name is { } name
                && name.StartsWith("Csiusa.", StringComparison.Ordinal) && name.EndsWith(".Infra", StringComparison.Ordinal))
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => type is { IsAbstract: false } && type.IsSubclassOf(typeof(DbContext)))
            .Select(type => type.Name)
            .ToList();

        var report = await Factory.Services.GetRequiredService<HealthCheckService>().CheckHealthAsync();

        Assert.NotEmpty(dbContexts);
        Assert.All(dbContexts, name => Assert.Equal(HealthStatus.Healthy,
            Assert.Contains(name, report.Entries).Status));
    }

    // /health says which part is up and which is down, by the check's name, not only whether something is.
    [Fact]
    public async Task Health_lists_every_check_by_name_with_its_status()
    {
        var response = await Factory.CreateClient().GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        var report = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Healthy", report.GetProperty("status").GetString());
        var checks = CheckStatuses(report);
        Assert.Equal("Healthy", Assert.Contains("self", checks));
        Assert.Equal("Healthy", Assert.Contains("BookingDbContext", checks));
    }

    // A probe reads the status code only, so the liveness endpoint stays the framework's plain word.
    [Fact]
    public async Task Alive_answers_with_the_plain_word_Healthy()
    {
        var response = await Factory.CreateClient().GetAsync("/alive");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/plain", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    // A check that throws reports its exception's message as its description. That can name a host or hold a
    // connection string, so the body carries the check's name and status and never the message.
    [Fact]
    public async Task A_failing_check_makes_health_unavailable_and_never_shows_its_message()
    {
        // The host is shared by every test, so the failing check is registered for this one request and removed.
        var registrations = Factory.Services.GetRequiredService<IOptions<HealthCheckServiceOptions>>().Value.Registrations;
        var failing = new HealthCheckRegistration("failing", new FailingCheck(), failureStatus: null, tags: null);
        registrations.Add(failing);
        try
        {
            var client = Factory.CreateClient();

            var health = await client.GetAsync("/health");
            var body = await health.Content.ReadAsStringAsync();
            var alive = await client.GetAsync("/alive");

            Assert.Equal(HttpStatusCode.ServiceUnavailable, health.StatusCode);
            using var report = JsonDocument.Parse(body);
            Assert.Equal("Unhealthy", report.RootElement.GetProperty("status").GetString());
            Assert.Equal("Unhealthy", Assert.Contains("failing", CheckStatuses(report.RootElement)));
            Assert.DoesNotContain("hunter2", body, StringComparison.Ordinal);
            // /alive asks only for checks tagged "live": a check that fails does not make the process look dead.
            Assert.Equal(HttpStatusCode.OK, alive.StatusCode);
        }
        finally
        {
            registrations.Remove(failing);
        }
    }

    private static Dictionary<string, string?> CheckStatuses(JsonElement report) => report.GetProperty("checks")
        .EnumerateArray()
        .ToDictionary(check => check.GetProperty("name").GetString()!, check => check.GetProperty("status").GetString());

    private sealed class FailingCheck : IHealthCheck
    {
        public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Host=db.internal;Password=hunter2");
    }
}
