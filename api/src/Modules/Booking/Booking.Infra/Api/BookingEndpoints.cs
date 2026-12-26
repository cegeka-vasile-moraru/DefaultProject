using System.Security.Claims;
using Csiusa.Booking.Application.Bookings;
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
    public static void MapBookingEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/organizations/{organizationId:guid}/bookings").WithTags("Booking");

        // Asking for ErrorOr<Created> makes Wolverine return the handler's result here rather than publish it.
        group.MapPost("/", async (Guid organizationId, BookRequest request, ClaimsPrincipal user, ICustomerDirectory customers,
            IMessageBus bus, CancellationToken ct) =>
        {
            var customerId = await customers.FindOrCreateIdAsync(user, ct);
            var result = request.SpecialistId is { } specialistId
                ? await bus.InvokeAsync<ErrorOr<Created>>(request.ToBookSpecialist(organizationId, customerId, specialistId), ct)
                : await bus.InvokeAsync<ErrorOr<Created>>(request.ToRequestBooking(organizationId, customerId), ct);
            return result.Match(
                _ => Results.Created($"/organizations/{organizationId}/bookings/{request.BookingId}", new { request.BookingId }),
                errors => errors.ToProblem());
        });

        // Someone else's Booking is a 404 like an unknown one, so the answer never tells that it exists.
        group.MapGet("/{id:guid}", async (Guid organizationId, Guid id, ClaimsPrincipal user, ICustomerDirectory customers,
            IBookingDetailsReader bookings, CancellationToken ct) =>
            await customers.FindIdAsync(user, ct) is { } customerId
            && await bookings.FindForCustomerAsync(customerId, organizationId, id, ct) is { } booking
                ? Results.Ok(booking.ToResponse())
                : Results.NotFound());

        group.MapPost("/{id:guid}/cancel", async (Guid organizationId, Guid id, ClaimsPrincipal user, ICustomerDirectory customers,
            IMessageBus bus, CancellationToken ct) =>
        {
            if (await customers.FindIdAsync(user, ct) is not { } customerId)
            {
                return Results.NotFound();
            }

            var result = await bus.InvokeAsync<ErrorOr<Updated>>(new CancelBooking(organizationId, id, customerId), ct);
            return result.Match(_ => Results.NoContent(), errors => errors.ToProblem());
        });

        // The caller's own, at every Organization.
        app.MapGroup("/bookings").WithTags("Booking")
            .MapGet("/", async (ClaimsPrincipal user, ICustomerDirectory customers, IBookingDetailsReader bookings, CancellationToken ct) =>
                Results.Ok(await customers.FindIdAsync(user, ct) is { } customerId
                    ? (await bookings.ListForCustomerAsync(customerId, ct)).Select(booking => booking.ToResponse())
                    : []));
    }
}
