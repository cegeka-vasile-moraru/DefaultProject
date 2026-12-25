using Csiusa.IntegrationEvents.Booking;
using Wolverine.ErrorHandling;
using Wolverine.Runtime.Handlers;

namespace Csiusa.Operations.Core.Notifications;

// Runs after the Booking transaction commits, in its own transaction, from a durable local queue.
public static class SendBookingConfirmationEmailHandler
{
    // A failed send is retried with growing pauses, then parked in the dead-letter table.
    public static void Configure(HandlerChain chain) =>
        chain.OnAnyException()
            .RetryWithCooldown(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(30))
            .Then.MoveToErrorQueue();

    public static Task Handle(BookingConfirmed confirmed, IEmailSender email, CancellationToken cancellationToken) =>
        email.SendAsync(new EmailMessage(
            // Placeholder recipient: the Customer's address comes with a later feature (GLOSSARY.md, "Open questions").
            To: $"customer:{confirmed.CustomerId}",
            Subject: "Your booking is confirmed",
            Body: $"Booking {confirmed.BookingId}: {confirmed.StartsAt:O} to {confirmed.EndsAt:O}."),
            cancellationToken);
}
