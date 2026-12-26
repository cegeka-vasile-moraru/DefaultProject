using System.Net;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Csiusa.Api.Tests;

public sealed class AuthenticationTests(ApiFactory factory) : ApiTest(factory)
{
    public static TheoryData<string, string?> RefusedTokens => new()
    {
        { "no token", null },
        { "not a token", "opaque" },
        { "another API's token", TestTokens.Create(audience: "https://another-api.test") },
        { "another issuer's token", TestTokens.Create(issuer: "https://another-tenant.test/") },
        { "an expired token", TestTokens.Create(expiresInYear: 2020) },
        { "a token signed with another key", TestTokens.Create(key: TestTokens.NewKey()) },
    };

    [Theory]
    [MemberData(nameof(RefusedTokens))]
    public async Task A_call_without_a_valid_token_is_a_401_problem(string reason, string? token)
    {
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = token is null ? null : new("Bearer", token);

        var response = await client.GetAsync("/bookings");

        Assert.True(response.StatusCode == HttpStatusCode.Unauthorized, $"{reason}: {response.StatusCode}");
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task A_valid_token_is_accepted() =>
        Assert.Equal(HttpStatusCode.OK, (await Factory.CreateClient().GetAsync("/identity")).StatusCode);

    // The whole list of what anyone can call: a new endpoint is not on it unless someone opens it on purpose.
    [Fact]
    public void Only_the_booking_page_the_admin_tools_and_the_development_tools_are_open()
    {
        var open = Factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .Where(endpoint => endpoint.Metadata.GetMetadata<Microsoft.AspNetCore.Authorization.IAllowAnonymous>() is not null)
            // In full below /organizations, where /manage must stay closed; by their first segment elsewhere.
            .Select(endpoint => "/" + endpoint.RoutePattern.RawText!.Trim('/'))
            .Select(route => route.StartsWith("/organizations", StringComparison.Ordinal) ? route : "/" + route.Split('/')[1])
            .Distinct()
            .Order(StringComparer.Ordinal);

        Assert.Equal(
            [
                "/alive", "/health", "/openapi", "/operations", "/organizations", "/organizations/{organizationId:guid}",
                "/organizations/{organizationId:guid}/free-days", "/organizations/{organizationId:guid}/services",
                "/organizations/{organizationId:guid}/specialists",
                "/organizations/{organizationId:guid}/weeks/{week}/free-times", "/scalar",
            ],
            open);
    }

    [Theory]
    [InlineData("POST", "/organizations")]
    [InlineData("PUT", "/organizations/11111111-1111-1111-1111-111111111111/manage")]
    [InlineData("DELETE", "/organizations/11111111-1111-1111-1111-111111111111/manage")]
    public async Task Changing_an_organization_needs_a_sign_in(string method, string path)
    {
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = null;
        using var request = new HttpRequestMessage(new HttpMethod(method), path);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.SendAsync(request)).StatusCode);
    }

    [Theory]
    [InlineData("GET", "/no-such-address", HttpStatusCode.NotFound)]
    [InlineData("DELETE", "/bookings", HttpStatusCode.MethodNotAllowed)]
    public async Task An_address_or_method_the_API_does_not_have_is_no_sign_in_problem(string method, string path, HttpStatusCode expected)
    {
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = null;
        using var request = new HttpRequestMessage(new HttpMethod(method), path);

        Assert.Equal(expected, (await client.SendAsync(request)).StatusCode);
    }
}
