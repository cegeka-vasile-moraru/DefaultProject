using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Options;

namespace Csiusa.Bff.Tests;

public sealed class RateLimitingTests
{
    // The real BFF with a small window, so the limit is reached in a few requests. /api/config is
    // served by the BFF itself, so no API needs to run behind it.
    [Fact]
    public async Task A_client_over_its_limit_gets_429_with_Retry_After()
    {
        await using var factory = new WebApplicationFactory<Program>();
        await using var bff = factory.WithWebHostBuilder(builder => builder
            .UseSetting("RateLimiting:PermitLimit", "3")
            .UseSetting("RateLimiting:Window", "00:01:00"));
        var client = bff.CreateClient();

        for (var i = 0; i < 3; i++)
        {
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/config")).StatusCode);
        }

        var limited = await client.GetAsync("/api/config");

        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        Assert.True(limited.Headers.RetryAfter?.Delta > TimeSpan.Zero, "Retry-After should say when to come back.");
    }

    [Theory]
    [InlineData("RateLimiting:PermitLimit", "0")]
    [InlineData("RateLimiting:Window", "00:00:00")]
    public async Task An_invalid_limit_stops_the_BFF_at_startup(string setting, string value)
    {
        await using var factory = new WebApplicationFactory<Program>();
        await using var bff = factory.WithWebHostBuilder(builder => builder.UseSetting(setting, value));

        var failure = Assert.Throws<OptionsValidationException>(() => bff.CreateClient());

        Assert.Contains(setting.Split(':')[1], failure.Message, StringComparison.Ordinal);
    }

    // The shipped limit is generous enough for a page load plus its API calls.
    [Fact]
    public async Task The_default_limit_lets_a_normal_burst_through()
    {
        await using var bff = new WebApplicationFactory<Program>();
        var client = bff.CreateClient();

        for (var i = 0; i < 50; i++)
        {
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/config")).StatusCode);
        }
    }
}
