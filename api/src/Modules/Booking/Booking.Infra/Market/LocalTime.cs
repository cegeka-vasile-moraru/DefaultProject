using Csiusa.Booking.Application.WorkWeeks;
using Microsoft.Extensions.Options;

namespace Csiusa.Booking.Infra.Market;

public sealed class LocalTime(IOptions<MarketOptions> market) : ILocalTime
{
    public TimeZoneInfo Zone { get; } = TimeZoneInfo.FindSystemTimeZoneById(market.Value.TimeZone);
}
