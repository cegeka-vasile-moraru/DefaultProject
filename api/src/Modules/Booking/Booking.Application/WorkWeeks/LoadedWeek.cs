using Csiusa.Booking.Domain.WorkWeeks;

namespace Csiusa.Booking.Application.WorkWeeks;

// LastConfirmed is only read for a week that is not confirmed itself: it is where the proposed hours come from.
// Schedule has those proposed hours in it.
public sealed record LoadedWeek(
    WorkWeek WorkWeek,
    WorkWeek? LastConfirmed,
    IReadOnlyList<Domain.Bookings.Booking> Bookings,
    WeekSchedule Schedule);
