using System.ComponentModel.DataAnnotations;

namespace Csiusa.Booking.Infra.Market;

// The one local market every Organization is in.
public sealed class MarketOptions
{
    public const string Section = "Booking:Market";

    [Required]
    public string Currency { get; init; } = string.Empty;

    // An IANA name ("Europe/Chisinau"), which Linux and Windows both know.
    [Required]
    public string TimeZone { get; init; } = string.Empty;
}
