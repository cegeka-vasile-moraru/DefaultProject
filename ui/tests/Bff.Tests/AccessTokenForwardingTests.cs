using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Csiusa.Bff.Tests;

// What the API gets from a call through the BFF.
public sealed class AccessTokenForwardingTests
{
    [Fact]
    public async Task The_API_gets_the_access_token_and_never_the_cookie()
    {
        await using var api = await FakeApi.StartAsync();
        await using var bff = new BffFactory { ApiAddress = api.Address };
        var browser = bff.CreateBrowser();
        await bff.SignInAsync(browser);

        var response = await browser.GetAsync("/api/bookings/1");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var headers = Assert.Single(api.Requests);
        Assert.Equal("Bearer access-token", headers["Authorization"]);
        Assert.DoesNotContain("Cookie", headers.Keys);
    }

    [Fact]
    public async Task An_anonymous_call_is_a_401_even_with_a_token_of_its_own()
    {
        await using var api = await FakeApi.StartAsync();
        await using var bff = new BffFactory { ApiAddress = api.Address };
        var browser = bff.CreateBrowser();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/bookings/1");
        request.Headers.Add("Authorization", "Bearer from-the-browser");

        var response = await browser.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.DoesNotContain("Authorization", Assert.Single(api.Requests).Keys);
    }

    [Fact]
    public async Task An_expiring_token_is_refreshed_before_the_call()
    {
        await using var api = await FakeApi.StartAsync();
        await using var bff = new BffFactory { ApiAddress = api.Address };
        var browser = bff.CreateBrowser();
        bff.Auth0.AccessTokenLifetime = TimeSpan.FromSeconds(30);
        await bff.SignInAsync(browser);

        await browser.GetAsync("/api/bookings/1");

        Assert.Equal("Bearer refreshed-token-1", Assert.Single(api.Requests)["Authorization"]);
        Assert.Equal("refresh-token", bff.Auth0.TokenRequests.Last()["refresh_token"]);
    }

    [Fact]
    public async Task Two_parallel_calls_with_an_expiring_token_both_succeed()
    {
        await using var api = await FakeApi.StartAsync();
        await using var bff = new BffFactory { ApiAddress = api.Address };
        var browser = bff.CreateBrowser();
        bff.Auth0.AccessTokenLifetime = TimeSpan.FromSeconds(30);
        await bff.SignInAsync(browser);

        var responses = await Task.WhenAll(browser.GetAsync("/api/bookings/1"), browser.GetAsync("/api/bookings/2"));

        Assert.All(responses, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        Assert.All(api.Requests, headers => Assert.StartsWith("Bearer refreshed-token-", headers["Authorization"], StringComparison.Ordinal));
        Assert.True((await browser.GetFromJsonAsync<JsonElement>("/api/auth/me")).GetProperty("signedIn").GetBoolean());
    }

    // For example a blocked user: Auth0 refuses the refresh token, so the session ends instead of living on.
    [Fact]
    public async Task A_refused_refresh_ends_the_session()
    {
        await using var api = await FakeApi.StartAsync();
        await using var bff = new BffFactory { ApiAddress = api.Address };
        var browser = bff.CreateBrowser();
        bff.Auth0.AccessTokenLifetime = TimeSpan.FromSeconds(30);
        await bff.SignInAsync(browser);
        bff.Auth0.RefusesRefresh = true;

        await browser.GetAsync("/api/bookings/1");
        await browser.GetAsync("/api/bookings/1");

        Assert.False((await browser.GetFromJsonAsync<JsonElement>("/api/auth/me")).GetProperty("signedIn").GetBoolean());
    }
}
