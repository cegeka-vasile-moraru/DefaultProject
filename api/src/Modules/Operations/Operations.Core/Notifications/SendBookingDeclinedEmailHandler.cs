using Csiusa.IntegrationEvents.Booking;
using Wolverine.Runtime.Handlers;

namespace Csiusa.Operations.Core.Notifications;

public static class SendBookingDeclinedEmailHandler
{
    public static void Configure(HandlerChain chain) => chain.RetryThenPark();

    public static Task Handle(BookingDeclined declined, IEmailSender email, CancellationToken cancellationToken) =>
        email.SendAsync(
            BookingEmail.To(declined.CustomerId, "We can't take your booking",
                $"{declined.ServiceName} at {declined.OrganizationName}",
                declined.StartsAt, declined.EndsAt, declined.BookingId),
            cancellationToken);
}
