using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Csiusa.Api.Tests;

// What a developer reaches for while the API runs in Development: the API explorer and /health.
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

    // module-structure.md: "each module registers checks for what it owns". A module's database is one of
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
}
