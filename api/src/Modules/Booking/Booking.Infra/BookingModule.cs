using Csiusa.Booking.Application;
using Csiusa.Booking.Infra.Api;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Hosting;

namespace Csiusa.Booking.Infra;

public static class BookingModule
{
    public static IHostApplicationBuilder AddBookingModule(this IHostApplicationBuilder builder)
    {
        builder.Services.AddBookingApplication();
        builder.Services.AddBookingInfra(builder.Configuration);
        return builder;
    }

    public static IEndpointRouteBuilder MapBookingModule(this IEndpointRouteBuilder app)
    {
        app.MapOrganizationEndpoints();
        app.MapServiceEndpoints();
        app.MapSpecialistEndpoints();
        app.MapWorkWeekEndpoints();
        app.MapBookingEndpoints();
        app.MapManageBookingEndpoints();
        return app;
    }
}
