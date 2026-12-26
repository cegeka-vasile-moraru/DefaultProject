using System.Diagnostics;
using System.Diagnostics.Metrics;
using ErrorOr;

namespace Csiusa.Booking.Application.Bookings;

// The Booking module's own spans and metrics. ServiceDefaults exports every Csiusa.* source and meter, so nothing
// else registers them. Tags carry ids and error codes, never personal data.
public static class BookingTelemetry
{
    public const string Name = "Csiusa.Booking";

    private static readonly ActivitySource ActivitySource = new(Name);

    private static readonly Meter Meter = new(Name);

    private static readonly Counter<long> Confirmed = Meter.CreateCounter<long>(
        "csiusa.booking.bookings.confirmed", "{booking}",
        "Bookings the domain accepted. One whose commit then fails, such as a duplicate id, still counts.");

    private static readonly Counter<long> Requested = Meter.CreateCounter<long>(
        "csiusa.booking.bookings.requested", "{booking}", "Requests the domain accepted, in a week that is not confirmed yet.");

    private static readonly Counter<long> Rejected = Meter.CreateCounter<long>(
        "csiusa.booking.bookings.rejected", "{booking}", "Bookings a business rule refused, by the first error's code.");

    // The domain decision, as a child of Wolverine's span for the command.
    internal static Activity? StartConfirming(Guid bookingId) =>
        ActivitySource.StartActivity("booking.confirm")?.SetTag("booking.id", bookingId);

    internal static Activity? StartRequesting(Guid bookingId) =>
        ActivitySource.StartActivity("booking.request")?.SetTag("booking.id", bookingId);

    internal static void RecordRequested(Activity? activity)
    {
        activity?.SetTag("booking.outcome", "requested");
        Requested.Add(1);
    }

    // No activity: a request that became Confirmed later.
    internal static void RecordConfirmed(Activity? activity = null)
    {
        activity?.SetTag("booking.outcome", "confirmed");
        Confirmed.Add(1);
    }

    // An expected failure: recorded on the span, not as an error status.
    internal static void RecordRejected(Activity? activity, IReadOnlyList<Error> errors)
    {
        var code = errors[0].Code;
        activity?.SetTag("booking.outcome", "rejected").SetTag("booking.rejection", code);
        Rejected.Add(1, new KeyValuePair<string, object?>("booking.rejection", code));
    }
}
