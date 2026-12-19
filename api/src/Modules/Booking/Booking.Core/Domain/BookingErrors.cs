using ErrorOr;

namespace Csiusa.Booking.Core.Domain;

// The expected ways a Booking use case can fail. Codes are stable: clients may match on them.
public static class BookingErrors
{
    public static readonly Error TimeSlotEndsBeforeStart = Error.Validation(
        code: "Booking.TimeSlot.EndsBeforeStart",
        description: "A TimeSlot must end after it starts.");
}
