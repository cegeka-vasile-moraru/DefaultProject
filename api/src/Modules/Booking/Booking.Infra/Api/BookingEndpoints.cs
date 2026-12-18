using Csiusa.Booking.Core.Application;
using Csiusa.Booking.Core.Domain;
using Csiusa.Booking.Infra.Contracts;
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

        group.MapPost("/", async (ConfirmBookingRequest request, IMessageBus bus, CancellationToken ct) =>
        {
            await bus.InvokeAsync(new ConfirmBooking(request.BookingId, request.CustomerId, request.SpecialistId,
                request.ServiceId, request.StartsAt, request.EndsAt), ct);
            return Results.Created($"/bookings/{request.BookingId}", new { request.BookingId });
        });

        group.MapGet("/{id:guid}", async (Guid id, IBookingRepository bookings, CancellationToken ct) =>
            await bookings.FindAsync(id, ct) is { } booking
                ? Results.Ok(BookingResponse.From(booking))
                : Results.NotFound());

        return app;
    }
}
