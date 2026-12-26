using Csiusa.IntegrationEvents.Booking;
using Wolverine.Runtime.Handlers;

namespace Csiusa.Operations.Core.Notifications;

public static class SendBookingCancelledEmailHandler
{
    public static void Configure(HandlerChain chain) => chain.RetryThenPark();

    public static Task Handle(BookingCancelled cancelled, IEmailSender email, CancellationToken cancellationToken) =>
        email.SendAsync(
            BookingEmail.To(cancelled.CustomerId, "Your booking is cancelled",
                $"{cancelled.ServiceName} at {cancelled.OrganizationName}",
                cancelled.StartsAt, cancelled.EndsAt, cancelled.BookingId),
            cancellationToken);
}
