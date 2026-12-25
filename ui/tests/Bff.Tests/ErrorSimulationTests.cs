using System.Net;

namespace Csiusa.Bff.Tests;

// The two errors the BFF causes itself, for the web app's /admin/errors page.
public sealed class ErrorSimulationTests
{
    [Fact]
    public async Task The_second_call_gets_429_with_Retry_After_and_other_calls_still_work()
    {
        await using var bff = new BffFactory();
        var client = bff.CreateBrowser();

        var first = await client.GetAsync("/api/operations/admin/errors/too-many-requests");
        var second = await client.GetAsync("/api/operations/admin/errors/too-many-requests");

        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, second.StatusCode);
        Assert.True(second.Headers.RetryAfter?.Delta > TimeSpan.Zero, "Retry-After should say when to come back.");
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/config")).StatusCode);
    }

    [Fact]
    public async Task An_API_that_is_down_is_a_502()
    {
        await using var bff = new BffFactory();

        var response = await bff.CreateBrowser().GetAsync("/api/operations/admin/errors/unreachable");

        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
    }
}
