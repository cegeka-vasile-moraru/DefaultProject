using Csiusa.Booking.Core.Application;
using Csiusa.Booking.Core.Domain.Bookings;
using Csiusa.Booking.Infra.Api;
using Csiusa.Booking.Infra.DAL;
using FluentValidation;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Wolverine;
using Wolverine.EntityFrameworkCore;

namespace Csiusa.Booking.Infra;

// The module's only entry points: the API host calls AddBookingModule and MapBookingModule.
public static class BookingModule
{
    public static WolverineOptions AddBookingModule(this WolverineOptions opts, string connectionString)
    {
        opts.Services.AddDbContextWithWolverineIntegration<BookingDbContext>(o =>
            o.UseNpgsql(connectionString,
                npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", BookingDbContext.Schema)));
        opts.Services.AddScoped<IBookingRepository, BookingRepository>();

        // The module's database, in /health: a CanConnect on BookingDbContext, reported under that name.
        opts.Services.AddHealthChecks().AddDbContextCheck<BookingDbContext>();

        // Message handlers and their validators live in Booking.Core.
        opts.Discovery.IncludeAssembly(typeof(ConfirmBooking).Assembly);
        opts.Services.AddValidatorsFromAssemblyContaining<ConfirmBooking>();
        return opts;
    }

    public static IEndpointRouteBuilder MapBookingModule(this IEndpointRouteBuilder app) => app.MapBookingEndpoints();
}
