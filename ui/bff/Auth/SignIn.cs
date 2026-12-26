using System.Globalization;
using System.Text.Json;
using Auth0.AspNetCore.Authentication;
using Csiusa.ServiceDefaults;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.HttpOverrides;

namespace Csiusa.Bff.Auth;

// Sign-in with Auth0: the BFF is the OAuth client and keeps the tokens (ADR-0010). The browser gets a session cookie.
internal static partial class SignIn
{
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromDays(30);

    public static void AddSignIn(this WebApplicationBuilder builder)
    {
        var section = builder.Configuration.GetSection(Auth0Options.Section);
        builder.Services.AddValidatedOptions<Auth0Options>(section);
        // DI is not built yet, so IOptions cannot be used here.
        var auth0 = section.Get<Auth0Options>() ?? new Auth0Options();

        builder.Services
            .AddAuth0WebAppAuthentication(options =>
            {
                options.Domain = auth0.Domain;
                options.ClientId = auth0.ClientId;
                options.ClientSecret = auth0.ClientSecret;
                options.CallbackPath = AuthEndpoints.Callback;
                options.AccessDeniedPath = "/";
                options.Scope = "openid profile email";
                if (builder.Environment.IsDevelopment())
                {
                    options.OpenIdConnectEvents = new OpenIdConnectEvents { OnTokenValidated = LogAuth0ResponseAsync };
                }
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

    private static Task LogAuth0ResponseAsync(TokenValidatedContext context)
    {
        if (context.TokenEndpointResponse is not { } response)
        {
            return Task.CompletedTask;
        }

        var logger = context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(SignIn));
        if (logger.IsEnabled(LogLevel.Information))
        {
            var summary = JsonSerializer.Serialize(new
            {
                access_token = Redact(response.AccessToken),
                id_token = Redact(response.IdToken),
                refresh_token = Redact(response.RefreshToken),
                token_type = string.Equals(response.TokenType, "Bearer", StringComparison.OrdinalIgnoreCase)
                    ? "Bearer"
                    : Redact(response.TokenType),
                expires_in = int.TryParse(response.ExpiresIn, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds)
                    ? (int?)seconds
                    : null,
                claimTypes = context.Principal?.Claims.Select(claim => claim.Type).Distinct(StringComparer.Ordinal),
            });
            LogAuth0Response(logger, summary);
        }

        return Task.CompletedTask;
    }

    private static string? Redact(string? value) => string.IsNullOrEmpty(value) ? null : "[redacted]";

    [LoggerMessage(Level = LogLevel.Information, Message = "Auth0 sign-in response: {Response}")]
    private static partial void LogAuth0Response(ILogger logger, string response);
}
