using System.ComponentModel.DataAnnotations;

namespace Csiusa.Api.ServiceRegistration;

[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes",
    Justification = "Created by the configuration binder.")]
internal sealed class Auth0Options
{
    public const string Section = "Auth0";

    [Required]
    [RegularExpression(@"[\w.-]+(:\d+)?", ErrorMessage = "Domain is the host name only, without https:// or a slash.")]
    public string Domain { get; init; } = string.Empty;

    // The identifier of this API in Auth0, character for character: a token for another one is refused.
    [Required]
    public string Audience { get; init; } = string.Empty;
}
