using Csiusa.Booking.Core;
using Csiusa.Booking.Infra.Api;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Hosting;

namespace Csiusa.Booking.Infra;

public static class BookingModule
{
    public static IHostApplicationBuilder AddBookingModule(this IHostApplicationBuilder builder)
    {
        builder.Services.AddBookingCore();
        builder.Services.AddBookingInfra(builder.Configuration);
        return builder;
    }

    public static IEndpointRouteBuilder MapBookingModule(this IEndpointRouteBuilder app) => app.MapBookingEndpoints();
}
