using Csiusa.Booking.Application.Bookings;
using Csiusa.Booking.Domain.Organizations;
using Csiusa.Booking.Domain.Specialists;
using Csiusa.Booking.Domain.WorkWeeks;
using ErrorOr;
using Wolverine.Attributes;

namespace Csiusa.Booking.Application.WorkWeeks;

// The week as its Organization sees it, before and after confirming it.
public sealed record GetWorkWeek([property: Audit] Guid OrganizationId, IsoWeek Week);

public sealed record WorkWeekOverview(string Week, DateOnly Monday, bool IsConfirmed, IReadOnlyList<SpecialistOverview> Specialists,
    IReadOnlyList<BookingDetails> Bookings);

public sealed record SpecialistOverview(Guid SpecialistId, string Name, IReadOnlyList<AvailableHours> Hours);

public static class GetWorkWeekHandler
{
    public static async Task<ErrorOr<WorkWeekOverview>> Handle(GetWorkWeek query, IOrganizationRepository organizations,
        IWorkWeekRepository workWeeks, ISpecialistRepository specialists, IBookingDetailsReader bookings, ILocalTime localTime,
        CancellationToken cancellationToken)
    {
        if (await organizations.FindAsync(query.OrganizationId, cancellationToken) is null)
        {
            return OrganizationErrors.NotFound;
        }

        var workWeek = await workWeeks.FindAsync(query.OrganizationId, query.Week, cancellationToken)
            ?? WorkWeek.Start(Guid.Empty, query.OrganizationId, query.Week);
        var hours = workWeek.HoursAfter(
                await workWeeks.FindLastConfirmedBeforeAsync(query.OrganizationId, query.Week, cancellationToken))
            .ToLookup(range => range.SpecialistId);
        var active = (await specialists.ListAsync(query.OrganizationId, cancellationToken)).Where(specialist => specialist.IsActive);

        return new WorkWeekOverview(query.Week.ToString(), query.Week.Monday, workWeek.IsConfirmed,
            [.. active.Select(specialist => new SpecialistOverview(specialist.Id, specialist.Name,
                [.. hours[specialist.Id].OrderBy(range => range.Date).ThenBy(range => range.From)]))],
            await bookings.ListForOrganizationAsync(query.OrganizationId, localTime.Zone.TimeSlotOf(query.Week), cancellationToken));
    }
}
