using Csiusa.Booking.Application.Bookings;
using Csiusa.Booking.Infra.Contracts;
using Csiusa.Http;
using ErrorOr;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Wolverine;

namespace Csiusa.Booking.Infra.Api;

// What the Organization does with its Customers' Bookings. BookingEndpoints has the Customer's side.
internal static class ManageBookingEndpoints
{
    public static void MapManageBookingEndpoints(this IEndpointRouteBuilder app)
    {
        var manage = app.MapManageGroup("/bookings/{id:guid}").WithTags("Booking");

        manage.MapPost("/assign", async (Guid organizationId, Guid id, AssignSpecialistRequest request, IMessageBus bus,
            CancellationToken ct) =>
        {
            var result = await bus.InvokeAsync<ErrorOr<Updated>>(new AssignSpecialist(organizationId, id, request.SpecialistId), ct);
            return result.Match(_ => Results.NoContent(), errors => errors.ToProblem());
        });

        manage.MapPost("/decline", async (Guid organizationId, Guid id, IMessageBus bus, CancellationToken ct) =>
        {
            var result = await bus.InvokeAsync<ErrorOr<Updated>>(new DeclineBooking(organizationId, id), ct);
            return result.Match(_ => Results.NoContent(), errors => errors.ToProblem());
        });

        manage.MapPost("/cancel", async (Guid organizationId, Guid id, IMessageBus bus, CancellationToken ct) =>
        {
            var result = await bus.InvokeAsync<ErrorOr<Updated>>(new CancelBooking(organizationId, id, CustomerId: null), ct);
            return result.Match(_ => Results.NoContent(), errors => errors.ToProblem());
        });
    }
}
