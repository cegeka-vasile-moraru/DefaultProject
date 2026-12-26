using Csiusa.ServiceDefaults;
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
        builder.Services.AddValidatedOptions<Auth0Options>(builder.Configuration.GetSection(Auth0Options.Section));

        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<Auth0Options>>((options, auth0) =>
            {
                options.Authority = $"https://{auth0.Value.Domain}/";
                options.Audience = auth0.Value.Audience;
                options.MapInboundClaims = false;
                options.TokenValidationParameters.ValidAlgorithms = [SecurityAlgorithms.RsaSha256];
            });

        // Every endpoint asks for a signed-in user
        builder.Services.AddAuthorizationBuilder().SetFallbackPolicy(new AuthorizationPolicyBuilder()
            .RequireAssertion(context => context.User.Identity is { IsAuthenticated: true } || IsNoEndpointOfOurs(context.Resource))
            .Build());
    }

    private static bool IsNoEndpointOfOurs(object? resource) =>
        resource is HttpContext context && context.GetEndpoint() is not RouteEndpoint;
}
