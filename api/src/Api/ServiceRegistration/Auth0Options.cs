using System.ComponentModel.DataAnnotations;

namespace Csiusa.Api.ServiceRegistration;

internal sealed class Auth0Options
{
    public const string Section = "Auth0";

    [Required]
    public string Domain { get; init; } = string.Empty;

    [Required]
    public string Audience { get; init; } = string.Empty;
}
