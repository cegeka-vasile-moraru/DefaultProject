using Csiusa.Booking.Infra.DAL;
using Csiusa.Database;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Csiusa.Booking.Infra;

internal static class BookingInfra
{
    public static IServiceCollection AddBookingInfra(this IServiceCollection services, IConfiguration configuration) =>
        services.AddBookingDatabase(configuration.GetAppDbConnectionString());
}
