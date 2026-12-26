using Csiusa.Booking.Application.WorkWeeks;
using Csiusa.Booking.Domain.WorkWeeks;
using Csiusa.Booking.Infra.Contracts;
using Csiusa.Http;
using ErrorOr;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Wolverine;

namespace Csiusa.Booking.Infra.Api;

internal static class WorkWeekEndpoints
{
    public static void MapWorkWeekEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGroup("/organizations/{organizationId:guid}/weeks/{week}").WithTags("WorkWeeks").AllowAnonymous()
            .MapGet("/free-times", async (Guid organizationId, IsoWeek week, Guid serviceId, Guid? specialistId, IMessageBus bus,
                CancellationToken ct) =>
            {
                var query = new FindFreeTimes(organizationId, week, serviceId, specialistId);
                var result = await bus.InvokeAsync<ErrorOr<FreeTimes>>(query, ct);
                return result.Match(freeTimes => Results.Ok(freeTimes.ToResponse()), errors => errors.ToProblem());
            });

        app.MapGroup("/organizations/{organizationId:guid}/free-days").WithTags("WorkWeeks").AllowAnonymous()
            .MapGet("/", async (Guid organizationId, Guid serviceId, IMessageBus bus, CancellationToken ct) =>
            {
                var result = await bus.InvokeAsync<ErrorOr<IReadOnlyList<FreeDay>>>(new FindFreeDays(organizationId, serviceId), ct);
                return result.Match(freeDays => Results.Ok(freeDays.Select(day => day.ToResponse())), errors => errors.ToProblem());
            });

        var manage = app.MapManageGroup("/weeks/{week}").WithTags("WorkWeeks");

        manage.MapGet("/", async (Guid organizationId, IsoWeek week, IMessageBus bus, CancellationToken ct) =>
        {
            var result = await bus.InvokeAsync<ErrorOr<WorkWeekOverview>>(new GetWorkWeek(organizationId, week), ct);
            return result.Match(overview => Results.Ok(overview.ToResponse()), errors => errors.ToProblem());
        });

        manage.MapPut("/specialists/{specialistId:guid}", async (Guid organizationId, IsoWeek week, Guid specialistId,
            SetSpecialistHoursRequest request, IMessageBus bus, CancellationToken ct) =>
        {
            var result = await bus.InvokeAsync<ErrorOr<Updated>>(request.ToCommand(organizationId, week, specialistId), ct);
            return result.Match(_ => Results.NoContent(), errors => errors.ToProblemWithBookings());
        });

        manage.MapPost("/confirm", async (Guid organizationId, IsoWeek week, IMessageBus bus, CancellationToken ct) =>
        {
            var result = await bus.InvokeAsync<ErrorOr<Updated>>(new ConfirmWorkWeek(organizationId, week), ct);
            return result.Match(_ => Results.NoContent(), errors => errors.ToProblem());
        });
    }
}
