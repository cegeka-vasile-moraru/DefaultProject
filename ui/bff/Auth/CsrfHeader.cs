namespace Csiusa.Bff.Auth;

// Another site can make the browser send our cookie, but not this header: that needs a CORS preflight, which the BFF
// never allows. SameSite=Strict on the cookie stops other sites too, but not another subdomain of our own.
internal static class CsrfHeader
{
    private const string Name = "X-CSRF";

    // The browser opens the first three as pages, which carry no headers of ours. /api/config is public.
    private static readonly PathString[] Exempt = [AuthEndpoints.Login, AuthEndpoints.Logout, AuthEndpoints.Callback, "/api/config"];

    public static void UseCsrfHeader(this WebApplication app) => app.Use((context, next) =>
    {
        var path = context.Request.Path;
        if (!path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase) || Exempt.Contains(path) || context.Request.Headers[Name] == "1")
        {
            return next(context);
        }

        // Not 401: the web app takes that as a session that ended.
        return Results.Problem(title: $"The {Name} header is missing.", statusCode: StatusCodes.Status403Forbidden)
            .ExecuteAsync(context);
    });
}
