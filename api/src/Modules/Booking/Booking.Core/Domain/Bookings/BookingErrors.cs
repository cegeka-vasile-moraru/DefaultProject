using ErrorOr;

namespace Csiusa.Booking.Core.Domain.Bookings;

// The expected ways a Booking use case can fail. Codes are stable: clients may match on them.
public static class BookingErrors
{
    public static readonly Error TimeSlotEndsBeforeStart = Error.Validation(
        code: "Booking.TimeSlot.EndsBeforeStart",
        description: "A TimeSlot must end after it starts.");

    // Placeholder limit, until the Workshop sets its own.
    public static readonly Error TimeSlotTooLong = Error.Validation(
        code: "Booking.TimeSlot.TooLong",
        description: "A Booking can last at most 8 hours.");

    public static readonly Error StartsInThePast = Error.Validation(
        code: "Booking.StartsInThePast",
        description: "A Booking cannot start in the past.");
}
