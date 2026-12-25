using System.Security.Cryptography;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace Csiusa.Api.Tests;

// Access tokens as Auth0 issues them, signed with a key of our own: no test needs a tenant.
public static class TestTokens
{
    public const string Domain = "auth0.test";
    public const string Audience = "https://api.test";
    private const string Issuer = $"https://{Domain}/";

    private static readonly RsaSecurityKey Key = NewKey();

    // What the API would otherwise download from Auth0.
    public static OpenIdConnectConfiguration Configuration { get; } = new() { Issuer = Issuer, SigningKeys = { Key } };

    public static string Create(string subject = "auth0|1", string audience = Audience, string issuer = Issuer,
        int expiresInYear = 2100, RsaSecurityKey? key = null) =>
        new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            NotBefore = new DateTime(2019, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            Expires = new DateTime(expiresInYear, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            Claims = new Dictionary<string, object> { ["sub"] = subject },
            SigningCredentials = new SigningCredentials(key ?? Key, SecurityAlgorithms.RsaSha256),
        });

    // Always the same id, so another key is refused for its signature and not for being unknown.
    public static RsaSecurityKey NewKey()
    {
        using var rsa = RSA.Create(2048);
        return new RsaSecurityKey(rsa.ExportParameters(includePrivateParameters: true)) { KeyId = "test-key" };
    }
}
