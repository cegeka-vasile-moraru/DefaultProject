using Csiusa.Booking.Domain.Organizations;
using Csiusa.Booking.Domain.WorkWeeks;
using Csiusa.Time;
using ErrorOr;
using Wolverine.Attributes;

namespace Csiusa.Booking.Application.WorkWeeks;

public sealed record ConfirmWorkWeek([property: Audit] Guid OrganizationId, IsoWeek Week);

public static class ConfirmWorkWeekHandler
{
    public static async Task<ErrorOr<Updated>> Handle(ConfirmWorkWeek command, IOrganizationRepository organizations,
        IWorkWeekRepository workWeeks, ILocalTime localTime, IDateTimeProvider clock, CancellationToken cancellationToken)
    {
        if (await workWeeks.LockAsync(command.OrganizationId, command.Week, cancellationToken) is not { } workWeek
            || await organizations.FindAsync(command.OrganizationId, cancellationToken) is null)
        {
            return OrganizationErrors.NotFound;
        }

        var lastConfirmed = await workWeeks.FindLastConfirmedBeforeAsync(command.OrganizationId, command.Week, cancellationToken);
        var confirmed = workWeek.Confirm(lastConfirmed, localTime.Zone.DateOf(clock.UtcNow));
        return confirmed.IsError ? confirmed.Errors : Result.Updated;
    }
}
