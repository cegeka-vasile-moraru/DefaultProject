using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Csiusa.Api.ServiceRegistration;

// Who calls: the BFF sends the user's Auth0 access token (ADR-0010). Auth0 is named only here, never in a module.
internal static class Authentication
{
    public static void AddTokenAuthentication(this WebApplicationBuilder builder)
    {
        builder.Services.AddOptions<Auth0Options>()
            .Bind(builder.Configuration.GetSection(Auth0Options.Section))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<Auth0Options>>((options, auth0) =>
            {
                options.Authority = $"https://{auth0.Value.Domain}/";
                options.Audience = auth0.Value.Audience;
                // Keeps "sub" as "sub", not a long XML name.
                options.MapInboundClaims = false;
                options.TokenValidationParameters.ValidAlgorithms = [SecurityAlgorithms.RsaSha256];
            });

        // Every endpoint asks for a signed-in user unless it says AllowAnonymous, so a new one is never open by mistake.
        builder.Services.AddAuthorizationBuilder().SetFallbackPolicy(new AuthorizationPolicyBuilder()
            .RequireAssertion(context => context.User.Identity is { IsAuthenticated: true } || IsNoEndpointOfOurs(context.Resource))
            .Build());
    }

    // The fallback policy also covers an address nobody mapped, and routing's own 405 and 415 answers. Without this they
    // would all be a 401, which sends whoever mistyped an address looking for a sign-in problem.
    private static bool IsNoEndpointOfOurs(object? resource) =>
        resource is HttpContext context && context.GetEndpoint() is not RouteEndpoint;
}
