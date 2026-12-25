using Auth0.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Csiusa.Bff.Auth;

// Under /api because the Angular dev server forwards nothing else.
internal static class AuthEndpoints
{
    public const string Login = "/api/auth/login";
    public const string Logout = "/api/auth/logout";
    public const string Callback = "/api/auth/callback";

    public static void MapAuth(this IEndpointRouteBuilder app)
    {
        app.MapGet(Login, (string? returnUrl) =>
        {
            // Only an address in this app: a link to our login must not send people to someone else's site.
            var target = RedirectHttpResult.IsLocalUrl(returnUrl) ? returnUrl : "/";
            var properties = new LoginAuthenticationPropertiesBuilder().WithRedirectUri(target).Build();
            properties.IsPersistent = true;
            return Results.Challenge(properties, [Auth0Constants.AuthenticationScheme]);
        });

        // Open to everyone: someone whose session already ended can still end the one at Auth0.
        app.MapPost(Logout, () => Results.SignOut(
            new LogoutAuthenticationPropertiesBuilder().WithRedirectUri("/").Build(),
            [CookieAuthenticationDefaults.AuthenticationScheme, Auth0Constants.AuthenticationScheme]));

        // 200 for an anonymous visitor too: not being signed in is an answer, not an error.
        app.MapGet("/api/auth/me", (HttpContext context) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return Results.Ok(new { signedIn = context.User.Identity?.IsAuthenticated == true, name = context.User.Identity?.Name });
        });
    }
}
