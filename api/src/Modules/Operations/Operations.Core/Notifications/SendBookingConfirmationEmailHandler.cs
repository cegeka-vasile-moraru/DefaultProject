using Csiusa.IntegrationEvents.Booking;
using Wolverine.Runtime.Handlers;

namespace Csiusa.Operations.Core.Notifications;

// Runs after the Booking transaction commits, in its own transaction, from a durable local queue. So do the other
// handlers here.
public static class SendBookingConfirmationEmailHandler
{
    public static void Configure(HandlerChain chain) => chain.RetryThenPark();

    public static Task Handle(BookingConfirmed confirmed, IEmailSender email, CancellationToken cancellationToken) =>
        email.SendAsync(
            BookingEmail.To(confirmed.CustomerId, "Your booking is confirmed",
                $"{confirmed.ServiceName} with {confirmed.SpecialistName} at {confirmed.OrganizationName}",
                confirmed.StartsAt, confirmed.EndsAt, confirmed.BookingId),
            cancellationToken);
}
