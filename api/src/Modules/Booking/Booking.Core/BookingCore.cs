using Csiusa.Booking.Core.Bookings;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Wolverine;

namespace Csiusa.Booking.Core;

public static class BookingCore
{
    public static IServiceCollection AddBookingCore(this IServiceCollection services)
    {
        services.ConfigureWolverine(opts => opts.Discovery.IncludeAssembly(typeof(BookingCore).Assembly));
        services.AddScoped<IValidator<ConfirmBooking>, ConfirmBookingValidator>();
        return services;
    }
}
