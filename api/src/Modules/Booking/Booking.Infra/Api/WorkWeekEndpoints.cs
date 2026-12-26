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
            return result.Match(_ => Results.NoContent(), errors => errors.ToProblem());
        });

        manage.MapPost("/confirm", async (Guid organizationId, IsoWeek week, IMessageBus bus, CancellationToken ct) =>
        {
            var result = await bus.InvokeAsync<ErrorOr<Updated>>(new ConfirmWorkWeek(organizationId, week), ct);
            return result.Match(_ => Results.NoContent(), errors => errors.ToProblem());
        });
    }
}
