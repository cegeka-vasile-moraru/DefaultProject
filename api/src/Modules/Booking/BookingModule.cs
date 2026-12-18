using DefaultProject.Modules.Booking.Application;
using DefaultProject.Modules.Booking.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Wolverine;
using Wolverine.EntityFrameworkCore;

namespace DefaultProject.Modules.Booking;

public static class BookingModule
{
    public static WolverineOptions AddBookingModule(this WolverineOptions opts, string connectionString)
    {
        opts.Services.AddDbContextWithWolverineIntegration<BookingDbContext>(o =>
            o.UseNpgsql(connectionString,
                npgsql => npgsql.MigrationsHistoryTable("__EFMigrationsHistory", BookingDbContext.Schema)));

        opts.Discovery.IncludeAssembly(typeof(BookingModule).Assembly);
        return opts;
    }

    public static IEndpointRouteBuilder MapBookingModule(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/bookings").WithTags("Booking");

        group.MapPost("/", async (ConfirmBooking command, IMessageBus bus, CancellationToken ct) =>
        {
            await bus.InvokeAsync(command, ct);
            return Results.Created($"/bookings/{command.BookingId}", new { command.BookingId });
        });

        group.MapGet("/{id:guid}", async (Guid id, BookingDbContext db, CancellationToken ct) =>
            await db.Bookings.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id, ct) is { } booking
                ? Results.Ok(booking)
                : Results.NotFound());

        return app;
    }
}
