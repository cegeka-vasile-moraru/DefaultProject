using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Web;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Csiusa.Bff.Tests;

// Auth0 as the BFF sees it from its own machine: the discovery document, the signing keys and the token endpoint. The
// login page itself is not here: a test reads the redirect to it and answers the callback as Auth0 would.
public sealed class FakeAuth0 : HttpMessageHandler
{
    public const string Domain = "auth0.test";
    public const string Audience = "https://api.test";
    public const string ClientId = "client-id";

    private readonly RsaSecurityKey _key = new(RSA.Create(2048)) { KeyId = "test-key" };
    private int _refreshes;

    // Shorter than a minute, and the BFF refreshes the token on the next request.
    public TimeSpan AccessTokenLifetime { get; set; } = TimeSpan.FromHours(1);

    public bool RefusesRefresh { get; set; }

    // The nonce of the login in progress, which the ID token repeats.
    public string? Nonce { get; set; }

    public ConcurrentQueue<Dictionary<string, string>> TokenRequests { get; } = new();

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
        request.RequestUri!.AbsolutePath switch
        {
            "/.well-known/openid-configuration" => Json(new
            {
                issuer = $"https://{Domain}/",
                authorization_endpoint = $"https://{Domain}/authorize",
                token_endpoint = $"https://{Domain}/oauth/token",
                jwks_uri = $"https://{Domain}/.well-known/jwks.json",
            }),
            "/.well-known/jwks.json" => Json(new { keys = new[] { PublicKey() } }),
            "/oauth/token" => Tokens(await FormAsync(request, cancellationToken)),
            _ => new HttpResponseMessage(HttpStatusCode.NotFound),
        };

    private HttpResponseMessage Tokens(Dictionary<string, string> form)
    {
        TokenRequests.Enqueue(form);
        if (form["grant_type"] != "refresh_token")
        {
            return Tokens("access-token", (int)AccessTokenLifetime.TotalSeconds, IdToken(Nonce));
        }

        return RefusesRefresh
            ? new HttpResponseMessage(HttpStatusCode.Forbidden) { Content = JsonContent.Create(new { error = "invalid_grant" }) }
            : Tokens($"refreshed-token-{Interlocked.Increment(ref _refreshes)}", 3600, IdToken(nonce: null));
    }

    private static HttpResponseMessage Tokens(string accessToken, int expiresIn, string idToken) => Json(new
    {
        access_token = accessToken,
        id_token = idToken,
        refresh_token = "refresh-token",
        token_type = "Bearer",
        expires_in = expiresIn,
    });

    private string IdToken(string? nonce)
    {
        var claims = new Dictionary<string, object> { ["sub"] = "auth0|1", ["name"] = "Ana" };
        if (nonce is not null)
        {
            claims["nonce"] = nonce;
        }

        return new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = $"https://{Domain}/",
            Audience = ClientId,
            Claims = claims,
            SigningCredentials = new SigningCredentials(_key, SecurityAlgorithms.RsaSha256),
        });
    }

    private object PublicKey()
    {
        var parameters = _key.Rsa.ExportParameters(includePrivateParameters: false);
        return new
        {
            kty = "RSA",
            use = "sig",
            alg = "RS256",
            kid = _key.KeyId,
            n = Base64UrlEncoder.Encode(parameters.Modulus),
            e = Base64UrlEncoder.Encode(parameters.Exponent),
        };
    }

    private static async Task<Dictionary<string, string>> FormAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var form = HttpUtility.ParseQueryString(await request.Content!.ReadAsStringAsync(cancellationToken));
        return form.AllKeys.ToDictionary(key => key!, key => form[key]!);
    }

    private static HttpResponseMessage Json(object body) => new(HttpStatusCode.OK) { Content = JsonContent.Create(body) };
}
