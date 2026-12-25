using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Web;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Options;

namespace Csiusa.Bff.Tests;

public sealed class SignInTests
{
    [Fact]
    public async Task Login_goes_to_Auth0_with_the_code_flow_and_PKCE()
    {
        await using var bff = new BffFactory();

        var response = await bff.CreateBrowser().GetAsync("/api/auth/login");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal($"https://{FakeAuth0.Domain}/authorize", response.Headers.Location!.GetLeftPart(UriPartial.Path));
        var query = HttpUtility.ParseQueryString(response.Headers.Location.Query);
        Assert.Equal("code", query["response_type"]);
        Assert.Equal("S256", query["code_challenge_method"]);
        Assert.NotNull(query["code_challenge"]);
        Assert.Equal(FakeAuth0.Audience, query["audience"]);
        Assert.Equal("openid profile email offline_access", query["scope"]);
    }

    // The Angular dev server and a load balancer both sit in front: Auth0 must send the browser back to them.
    [Fact]
    public async Task Login_returns_to_the_address_the_browser_used()
    {
        await using var bff = new BffFactory();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/login");
        request.Headers.Add("X-Forwarded-Host", "localhost:4200");
        request.Headers.Add("X-Forwarded-Proto", "http");

        var response = await bff.CreateBrowser().SendAsync(request);

        Assert.Equal("http://localhost:4200/api/auth/callback",
            HttpUtility.ParseQueryString(response.Headers.Location!.Query)["redirect_uri"]);
    }

    [Theory]
    [InlineData("/bookings?day=1", "/bookings?day=1")]
    [InlineData("https://evil.example/", "/")]
    [InlineData("//evil.example/", "/")]
    public async Task After_login_only_an_address_of_this_app_is_opened(string returnTo, string opened)
    {
        await using var bff = new BffFactory();

        var response = await bff.SignInAsync(bff.CreateBrowser(), returnTo);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(opened, response.Headers.Location!.OriginalString);
    }

    [Fact]
    public async Task Me_is_anonymous_before_login_and_has_the_name_after_it()
    {
        await using var bff = new BffFactory();
        var browser = bff.CreateBrowser();

        var before = await browser.GetFromJsonAsync<JsonElement>("/api/auth/me");
        await bff.SignInAsync(browser);
        var after = await browser.GetFromJsonAsync<JsonElement>("/api/auth/me");

        Assert.False(before.GetProperty("signedIn").GetBoolean());
        Assert.True(after.GetProperty("signedIn").GetBoolean());
        Assert.Equal("Ana", after.GetProperty("name").GetString());
    }

    [Fact]
    public async Task The_browser_gets_a_small_locked_down_cookie_and_no_token()
    {
        await using var bff = new BffFactory();
        var browser = bff.CreateBrowser();

        var response = await bff.SignInAsync(browser);
        var me = await browser.GetStringAsync("/api/auth/me");

        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"), value => value.StartsWith("session=", StringComparison.Ordinal));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("expires=", cookie, StringComparison.OrdinalIgnoreCase);
        // The tokens alone would take more: they are on the server, and the cookie only holds their key.
        Assert.True(cookie.Length < 1000, $"The cookie has {cookie.Length} characters.");
        Assert.DoesNotContain("token", me, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Logout_ends_the_session_here_and_at_Auth0()
    {
        await using var bff = new BffFactory();
        var browser = bff.CreateBrowser();
        await bff.SignInAsync(browser);

        var response = await browser.PostAsync("/api/auth/logout", content: null);
        var me = await browser.GetFromJsonAsync<JsonElement>("/api/auth/me");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal($"https://{FakeAuth0.Domain}/v2/logout", response.Headers.Location!.GetLeftPart(UriPartial.Path));
        Assert.Equal("https://localhost/", HttpUtility.ParseQueryString(response.Headers.Location.Query)["returnTo"]);
        Assert.False(me.GetProperty("signedIn").GetBoolean());
    }

    [Theory]
    [InlineData("/api/auth/me", HttpStatusCode.Forbidden)]
    [InlineData("/api/bookings/1", HttpStatusCode.Forbidden)]
    [InlineData("/api/config", HttpStatusCode.OK)]
    [InlineData("/api/auth/login", HttpStatusCode.Redirect)]
    public async Task A_call_without_the_CSRF_header_is_refused_unless_it_is_a_page_or_public(string path, HttpStatusCode expected)
    {
        await using var bff = new BffFactory();
        var browser = bff.CreateBrowser();
        browser.DefaultRequestHeaders.Remove("X-CSRF");

        Assert.Equal(expected, (await browser.GetAsync(path)).StatusCode);
    }

    [Theory]
    [InlineData("Auth0:Audience", "", "Audience")]
    [InlineData("Auth0:ClientSecret", "", "ClientSecret")]
    [InlineData("Auth0:Domain", "https://tenant.eu.auth0.com/", "without https://")]
    public async Task A_missing_or_invalid_setting_stops_the_BFF_at_startup(string setting, string value, string expected)
    {
        await using var factory = new BffFactory();
        await using var bff = factory.WithWebHostBuilder(builder => builder.UseSetting(setting, value));

        var failure = Assert.Throws<OptionsValidationException>(() => bff.CreateClient());

        Assert.Contains(expected, failure.Message, StringComparison.Ordinal);
    }
}
