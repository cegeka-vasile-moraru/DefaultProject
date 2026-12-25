using System.ComponentModel.DataAnnotations;

namespace Csiusa.Bff.Auth;

internal sealed class Auth0Options
{
    public const string Section = "Auth0";

    [Required]
    [RegularExpression(@"[\w.-]+(:\d+)?", ErrorMessage = "Domain is the host name only, without https:// or a slash.")]
    public string Domain { get; init; } = string.Empty;

    // The identifier of the API in Auth0. Without it Auth0 issues an access token our API cannot validate.
    [Required]
    public string Audience { get; init; } = string.Empty;

    [Required]
    public string ClientId { get; init; } = string.Empty;

    [Required]
    public string ClientSecret { get; init; } = string.Empty;
}
