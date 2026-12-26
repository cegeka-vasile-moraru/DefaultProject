using Csiusa.Booking.Domain.Specialists;
using Csiusa.Booking.Domain.WorkWeeks;

namespace Csiusa.Booking.Domain.Bookings;

// What happens to all of a week's requests together (ADR-0012).
public static class BookingRequests
{
    // The week was just confirmed. Returns the requests that became Confirmed; any other holds nobody from now on and
    // waits for the Organization to answer.
    public static IReadOnlyList<Booking> Confirm(IEnumerable<Booking> bookings, IReadOnlyCollection<Specialist> specialists,
        WeekSchedule schedule, DateTimeOffset now)
    {
        var requests = bookings
            .Where(booking => booking.Status == BookingStatus.Requested && booking.StartsAt >= now)
            .OrderBy(booking => booking.CreatedAt)
            .ToList();

        // First everyone who can keep their Specialist, so that nobody is moved into a time that is already held.
        foreach (var request in requests)
        {
            var holder = specialists.FirstOrDefault(specialist => specialist.Id == request.HeldSpecialistId);
            if (holder is not null && holder.CanPerform(request.ServiceId) && schedule.IsWorking(holder.Id, request.TimeSlot))
            {
                request.ConfirmWith(holder.Id);
            }
            else
            {
                request.HoldNobody();
            }
        }

        foreach (var request in requests.Where(request => request.Status == BookingStatus.Requested))
        {
            if (schedule.FindFree(specialists, request.ServiceId, request.TimeSlot) is { } free)
            {
                request.ConfirmWith(free.Id);
            }
        }

        return [.. requests.Where(request => request.Status == BookingStatus.Confirmed)];
    }
}
