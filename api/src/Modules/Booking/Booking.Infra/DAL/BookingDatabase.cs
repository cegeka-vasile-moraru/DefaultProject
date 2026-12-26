using Csiusa.Booking.Application.Bookings;
using Csiusa.Booking.Domain.Bookings;
using Csiusa.Booking.Domain.Organizations;
using Csiusa.Booking.Domain.Services;
using Csiusa.Booking.Domain.Specialists;
using Csiusa.Booking.Domain.WorkWeeks;
using Csiusa.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Wolverine.EntityFrameworkCore;

namespace Csiusa.Booking.Infra.DAL;

// Registers the module's persistence: the DbContext, its migrations and health check, and the repositories on it.
internal static class BookingDatabase
{
    public static IServiceCollection AddBookingDatabase(this IServiceCollection services, string connectionString)
    {
        services.AddDbContextWithWolverineIntegration<BookingDbContext>(o =>
            o.UseNpgsql(connectionString,
                npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", BookingDbContext.Schema)));

        services.AddMigration<BookingDbContext>();

        services.AddHealthChecks().AddDbContextCheck<BookingDbContext>();

        services.AddScoped<IBookingRepository, BookingRepository>();
        services.AddScoped<IBookingDetailsReader, BookingDetailsReader>();
        services.AddScoped<IOrganizationNamesReader, OrganizationNamesReader>();
        services.AddScoped<IOrganizationRepository, OrganizationRepository>();
        services.AddScoped<IServiceRepository, ServiceRepository>();
        services.AddScoped<ISpecialistRepository, SpecialistRepository>();
        services.AddScoped<IWorkWeekRepository, WorkWeekRepository>();
        return services;
    }
}
