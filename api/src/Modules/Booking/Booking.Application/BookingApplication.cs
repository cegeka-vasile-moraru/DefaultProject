using Csiusa.Booking.Application.Bookings;
using Csiusa.Booking.Application.Organizations;
using Csiusa.Booking.Application.Services;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Wolverine;

namespace Csiusa.Booking.Application;

public static class BookingApplication
{
    public static IServiceCollection AddBookingApplication(this IServiceCollection services)
    {
        services.ConfigureWolverine(opts => opts.Discovery.IncludeAssembly(typeof(BookingApplication).Assembly));
        services.AddScoped<IValidator<ConfirmBooking>, ConfirmBookingValidator>();
        services.AddScoped<IValidator<CreateOrganization>, CreateOrganizationValidator>();
        services.AddScoped<IValidator<UpdateOrganization>, UpdateOrganizationValidator>();
        services.AddScoped<IValidator<AddService>, AddServiceValidator>();
        services.AddScoped<IValidator<UpdateService>, UpdateServiceValidator>();
        return services;
    }
}
