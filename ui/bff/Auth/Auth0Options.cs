using System.ComponentModel.DataAnnotations;

namespace Csiusa.Bff.Auth;

internal sealed class Auth0Options
{
    public const string Section = "Auth0";

    [Required]
    public string Domain { get; init; } = string.Empty;

    [Required]
    public string Audience { get; init; } = string.Empty;

    [Required]
    public string ClientId { get; init; } = string.Empty;

    [Required]
    public string ClientSecret { get; init; } = string.Empty;
}
