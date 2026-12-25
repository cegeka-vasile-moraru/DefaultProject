using Auth0.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;

namespace Csiusa.Bff.Auth;

// Sign-in with Auth0: the BFF is the OAuth client and keeps the tokens (ADR-0010). The browser gets a session cookie.
internal static class SignIn
{
    // As long as a refresh token may stay unused in Auth0.
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromDays(30);

    public static void AddSignIn(this WebApplicationBuilder builder)
    {
        var auth0 = ReadSettings(builder.Configuration);

        builder.Services
            .AddAuth0WebAppAuthentication(options =>
            {
                options.Domain = auth0.Domain;
                options.ClientId = auth0.ClientId;
                options.ClientSecret = auth0.ClientSecret;
                options.CallbackPath = AuthEndpoints.Callback;
                options.AccessDeniedPath = "/";
                options.Scope = "openid profile email";
            })
            // Also what turns on the code flow and PKCE: without it the SDK asks for an ID token only.
            .WithAccessToken(options =>
            {
                options.Audience = auth0.Audience;
                options.UseRefreshTokens = true;
                options.RebuildPrincipalOnRefresh = true;
                options.Events = new Auth0WebAppWithAccessTokenEvents
                {
                    OnMissingRefreshToken = context => context.SignOutAsync(),
                };
            })
            .WithSessionStore<DistributedTicketStore>();

        // In memory: a restart signs everyone out, and two instances would not share sessions.
        builder.Services.AddDistributedMemoryCache();

        builder.Services.Configure<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme, options =>
        {
            options.Cookie.Name = "session";
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.ExpireTimeSpan = SessionLifetime;
            options.SlidingExpiration = true;
        });

        builder.Services.AddAuthorization();

        // Auth0 sends the browser back to the address it came from, which only the proxy in front knows. Only a proxy on
        // this machine is trusted; a deployed one must be added to KnownProxies.
        builder.Services.Configure<ForwardedHeadersOptions>(options =>
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost);
    }

    // The SDK reads its settings while it is registered, before ValidateOnStart would check them.
    private static Auth0Options ReadSettings(ConfigurationManager configuration)
    {
        var settings = new Auth0Options();
        configuration.GetSection(Auth0Options.Section).Bind(settings);

        var result = new DataAnnotationValidateOptions<Auth0Options>(name: null).Validate(name: null, settings);
        return result.Failed
            ? throw new OptionsValidationException(Auth0Options.Section, typeof(Auth0Options), result.Failures)
            : settings;
    }
}
