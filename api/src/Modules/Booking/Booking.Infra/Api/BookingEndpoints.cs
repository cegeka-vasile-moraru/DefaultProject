using Csiusa.Booking.Core.Domain.Bookings;
using Csiusa.Booking.Infra.Contracts;
using Csiusa.Http;
using ErrorOr;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Wolverine;

namespace Csiusa.Booking.Infra.Api;

internal static class BookingEndpoints
{
    public static IEndpointRouteBuilder MapBookingEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/bookings").WithTags("Booking");

        // Asking for ErrorOr<Created> makes Wolverine return the handler's result here rather than publish it.
        group.MapPost("/", async (ConfirmBookingRequest request, IMessageBus bus, CancellationToken ct) =>
        {
            var result = await bus.InvokeAsync<ErrorOr<Created>>(request.ToCommand(), ct);
            return result.Match(
                _ => Results.Created($"/bookings/{request.BookingId}", new { request.BookingId }),
                errors => errors.ToProblem());
        });

        group.MapGet("/{id:guid}", async (Guid id, IBookingRepository bookings, CancellationToken ct) =>
            await bookings.FindAsync(id, ct) is { } booking
                ? Results.Ok(booking.ToResponse())
                : Results.NotFound());

        return app;
    }
}
