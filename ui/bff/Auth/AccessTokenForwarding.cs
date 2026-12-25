using Microsoft.AspNetCore.Authentication;
using Yarp.ReverseProxy.Transforms;

namespace Csiusa.Bff.Auth;

// The API gets the access token of the session and nothing the browser sent for it: not the cookie, and not an
// Authorization header of its own.
internal static class AccessTokenForwarding
{
    public static IReverseProxyBuilder AddAccessTokenForwarding(this IReverseProxyBuilder proxy) =>
        proxy.AddTransforms(transforms => transforms.AddRequestTransform(async context =>
        {
            var token = await context.HttpContext.GetTokenAsync("access_token");
            context.ProxyRequest.Headers.Remove("Cookie");
            context.ProxyRequest.Headers.Authorization = token is null ? null : new("Bearer", token);
        }));
}
