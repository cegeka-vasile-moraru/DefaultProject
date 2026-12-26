using ErrorOr;

namespace Csiusa.Booking.Domain.Bookings;

// The expected ways a Booking use case can fail. Codes are stable: clients may match on them.
public static class BookingErrors
{
    public static readonly Error StartsInThePast = Error.Validation(
        code: "Booking.StartsInThePast",
        description: "A Booking cannot start in the past.");

    public static readonly Error StartsTooFarAhead = Error.Validation(
        code: "Booking.StartsTooFarAhead",
        description: "A Booking can start at most 8 weeks from now.");

    public static readonly Error StartsBetweenSteps = Error.Validation(
        code: "Booking.StartsBetweenSteps",
        description: "A Booking starts on the hour or 15, 30 or 45 minutes past it.");

    public static readonly Error ServiceNotPerformed = Error.Conflict(
        code: "Booking.ServiceNotPerformed",
        description: "This Specialist does not perform this Service.");

    public static readonly Error OutsideHours = Error.Conflict(
        code: "Booking.OutsideHours",
        description: "This Specialist does not work at this time.");

    public static readonly Error TimeTaken = Error.Conflict(
        code: "Booking.TimeTaken",
        description: "This time was just taken.");

    public static readonly Error NobodyFree = Error.Conflict(
        code: "Booking.NobodyFree",
        description: "Nobody is free at this time.");

    public static readonly Error SpecialistRequired = Error.Conflict(
        code: "Booking.SpecialistRequired",
        description: "The hours of this week are confirmed, so a Specialist must be chosen.");

    public static readonly Error ServiceNotDefault = Error.Conflict(
        code: "Booking.ServiceNotDefault",
        description: "This Service can only be booked once the hours of the week are confirmed.");

    public static readonly Error NotFound = Error.NotFound(
        code: "Booking.NotFound",
        description: "There is no such Booking.");

    public static readonly Error NotRequested = Error.Conflict(
        code: "Booking.NotRequested",
        description: "This Booking is not waiting for an answer.");

    public static readonly Error AlreadyClosed = Error.Conflict(
        code: "Booking.AlreadyClosed",
        description: "This Booking was already declined or cancelled.");

    public static readonly Error AlreadyStarted = Error.Conflict(
        code: "Booking.AlreadyStarted",
        description: "This Booking has already started.");

    // The key of WouldBeCancelled's metadata.
    public const string BookingsKey = "bookings";

    // Not a field like the others: it carries the Bookings, for who asked to see before deciding.
    public static Error WouldBeCancelled<T>(IReadOnlyList<T> bookings) => Error.Conflict(
        code: "Booking.WouldBeCancelled",
        description: "This change would cancel Bookings. Move them to another Specialist, or repeat it with cancelBookings.",
        metadata: new Dictionary<string, object> { [BookingsKey] = bookings });
}
