using System.ComponentModel.DataAnnotations;

namespace Csiusa.Booking.Infra.Market;

// The one local market every Organization is in.
internal sealed class MarketOptions
{
    public const string Section = "Booking:Market";

    [Required]
    public string Currency { get; init; } = string.Empty;
}
