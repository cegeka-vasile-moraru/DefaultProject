using Csiusa.Booking.Application.WorkWeeks;
using Csiusa.Booking.Infra.DAL;
using Csiusa.Booking.Infra.Market;
using Csiusa.Database;
using Csiusa.ServiceDefaults;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Csiusa.Booking.Infra;

internal static class BookingInfra
{
    public static IServiceCollection AddBookingInfra(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddValidatedOptions<MarketOptions>(configuration.GetSection(MarketOptions.Section));
        services.AddSingleton<ILocalTime, LocalTime>();
        return services.AddBookingDatabase(configuration.GetAppDbConnectionString());
    }
}
