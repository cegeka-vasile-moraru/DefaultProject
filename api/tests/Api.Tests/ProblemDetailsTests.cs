using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Mvc;

namespace Csiusa.Api.Tests;

// Every error response is a ProblemDetails, even when no endpoint wrote a body.
public sealed class ProblemDetailsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task An_unknown_booking_is_a_404_problem()
    {
        var path = $"/bookings/{Guid.NewGuid()}";

        var response = await factory.CreateClient().GetAsync(path);

        await AssertProblem(response, HttpStatusCode.NotFound, path);
    }

    [Fact]
    public async Task An_unreadable_body_is_a_400_problem()
    {
        using var body = new StringContent("{ not json", Encoding.UTF8, "application/json");

        var response = await factory.CreateClient().PostAsync("/bookings", body);

        await AssertProblem(response, HttpStatusCode.BadRequest, "/bookings");
    }

    private static async Task AssertProblem(HttpResponseMessage response, HttpStatusCode status, string path)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal((int)status, problem!.Status);
        Assert.Equal(path, problem.Instance);
        Assert.True(problem.Extensions.ContainsKey("traceId"));
    }
}
