using System.Net;
using System.Web;
using Auth0.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace Csiusa.Bff.Tests;

// The real BFF with made-up Auth0 settings, in front of a fake Auth0: no test needs a tenant or a secret.
public sealed class BffFactory : WebApplicationFactory<Program>
{
    public FakeAuth0 Auth0 { get; } = new();

    // Where the BFF forwards /api to. Set it before the first client.
    public Uri? ApiAddress { get; set; }

    // As the web app calls it: over https, because the session cookie is Secure, and with the header it always sends.
    public HttpClient CreateBrowser()
    {
        var browser = CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
        });
        browser.DefaultRequestHeaders.Add("X-CSRF", "1");
        return browser;
    }

    // Signs in through the whole flow, and returns the response that sets the session cookie.
    public async Task<HttpResponseMessage> SignInAsync(HttpClient browser, string returnTo = "/")
    {
        var login = await browser.GetAsync($"/api/auth/login?returnUrl={Uri.EscapeDataString(returnTo)}");
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        var authorize = HttpUtility.ParseQueryString(login.Headers.Location!.Query);
        Auth0.Nonce = authorize["nonce"];

        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["code"] = "code",
            ["state"] = authorize["state"]!,
        });
        return await browser.PostAsync("/api/auth/callback", form);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Auth0:Domain", FakeAuth0.Domain);
        builder.UseSetting("Auth0:Audience", FakeAuth0.Audience);
        builder.UseSetting("Auth0:ClientId", FakeAuth0.ClientId);
        builder.UseSetting("Auth0:ClientSecret", "client-secret");
        if (ApiAddress is not null)
        {
            builder.UseSetting("services:api:http:0", ApiAddress.ToString());
        }

        builder.ConfigureTestServices(services => services.Configure<OpenIdConnectOptions>(
            Auth0Constants.AuthenticationScheme, options => options.BackchannelHttpHandler = Auth0));
    }
}
