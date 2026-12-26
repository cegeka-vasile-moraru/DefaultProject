using System.Globalization;
using Wolverine.ErrorHandling;
using Wolverine.Runtime.Handlers;

namespace Csiusa.Operations.Core.Notifications;

// What the emails about a Booking have in common.
internal static class BookingEmail
{
    // A failed send is retried with growing pauses, then parked in the dead-letter table.
    public static void RetryThenPark(this HandlerChain chain) =>
        chain.OnAnyException()
            .RetryWithCooldown(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(30))
            .Then.MoveToErrorQueue();

    // `startsAt` and `endsAt` come with the local offset, so they are written as they are.
    public static EmailMessage To(Guid customerId, string subject, string booked, DateTimeOffset startsAt, DateTimeOffset endsAt,
        Guid bookingId) => new(
        // Placeholder recipient: the Customer's address comes with a later feature (GLOSSARY.md, "Open questions").
        To: $"customer:{customerId}",
        Subject: subject,
        Body: string.Create(CultureInfo.InvariantCulture,
            $"{booked}\n{startsAt:dddd, d MMMM yyyy, HH:mm} to {endsAt:HH:mm}\nBooking {bookingId}"));
}
