using ErrorOr;

namespace Csiusa.Booking.Domain.WorkWeeks;

public static class WorkWeekErrors
{
    public static readonly Error Over = Error.Conflict(
        code: "WorkWeek.Over",
        description: "This week is over.");

    public static readonly Error AlreadyConfirmed = Error.Conflict(
        code: "WorkWeek.AlreadyConfirmed",
        description: "This week is already confirmed.");

    public static readonly Error NotConfirmed = Error.Conflict(
        code: "WorkWeek.NotConfirmed",
        description: "The hours of this week are not confirmed yet, so no Specialist can be chosen.");

    public static readonly Error HoursOutsideTheWeek = Error.Validation(
        code: "WorkWeek.Hours.OutsideTheWeek",
        description: "Every date must be in this week.");

    public static readonly Error HoursEndBeforeStart = Error.Validation(
        code: "WorkWeek.Hours.EndBeforeStart",
        description: "Hours must end after they start, on the same day.");

    public static readonly Error HoursOverlap = Error.Validation(
        code: "WorkWeek.Hours.Overlap",
        description: "Hours on the same day cannot overlap.");
}
