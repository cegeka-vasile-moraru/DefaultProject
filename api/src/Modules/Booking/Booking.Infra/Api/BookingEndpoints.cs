using System.Security.Claims;
using Csiusa.Booking.Application.Bookings;
using Csiusa.Booking.Domain.Bookings;
using Csiusa.Booking.Infra.Contracts;
using Csiusa.Http;
using Csiusa.Identity.Contracts;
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
        group.MapPost("/", async (ConfirmBookingRequest request, ClaimsPrincipal user, ICustomerDirectory customers,
            IMessageBus bus, CancellationToken ct) =>
        {
            var customerId = await customers.FindOrCreateIdAsync(user, ct);
            var result = await bus.InvokeAsync<ErrorOr<Created>>(request.ToCommand(customerId), ct);
            return result.Match(
                _ => Results.Created($"/bookings/{request.BookingId}", new { request.BookingId }),
                errors => errors.ToProblem());
        });

        // Someone else's Booking is a 404 like an unknown one, so the answer never tells that it exists.
        group.MapGet("/{id:guid}", async (Guid id, ClaimsPrincipal user, ICustomerDirectory customers,
            IBookingRepository bookings, CancellationToken ct) =>
            await customers.FindIdAsync(user, ct) is { } customerId
            && await bookings.FindAsync(id, customerId, ct) is { } booking
                ? Results.Ok(booking.ToResponse())
                : Results.NotFound());

        return app;
    }
}
