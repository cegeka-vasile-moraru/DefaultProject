using Csiusa.Booking.Application.Bookings;
using Csiusa.Booking.Application.Organizations;
using Csiusa.Booking.Application.Services;
using Csiusa.Booking.Application.Specialists;
using Csiusa.Booking.Application.WorkWeeks;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Wolverine;

namespace Csiusa.Booking.Application;

public static class BookingApplication
{
    public static IServiceCollection AddBookingApplication(this IServiceCollection services)
    {
        services.ConfigureWolverine(opts => opts.Discovery.IncludeAssembly(typeof(BookingApplication).Assembly));
        services.AddScoped<AffectedBookings>();
        services.AddScoped<BookingAnnouncer>();
        services.AddScoped<IValidator<BookSpecialist>, BookSpecialistValidator>();
        services.AddScoped<IValidator<RequestBooking>, RequestBookingValidator>();
        services.AddScoped<IValidator<AssignSpecialist>, AssignSpecialistValidator>();
        services.AddScoped<OrganizationClosing>();
        services.AddScoped<IValidator<CreateOrganization>, CreateOrganizationValidator>();
        services.AddScoped<IValidator<UpdateOrganization>, UpdateOrganizationValidator>();
        services.AddScoped<ActiveServices>();
        services.AddScoped<IValidator<AddService>, AddServiceValidator>();
        services.AddScoped<IValidator<UpdateService>, UpdateServiceValidator>();
        services.AddScoped<SpecialistDeparture>();
        services.AddScoped<IValidator<AddSpecialist>, AddSpecialistValidator>();
        services.AddScoped<IValidator<UpdateSpecialist>, UpdateSpecialistValidator>();
        services.AddScoped<WeekLoader>();
        services.AddScoped<IValidator<SetSpecialistHours>, SetSpecialistHoursValidator>();
        return services;
    }
}
