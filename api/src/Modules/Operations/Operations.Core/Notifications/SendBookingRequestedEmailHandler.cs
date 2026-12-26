using Csiusa.IntegrationEvents.Booking;
using Wolverine.Runtime.Handlers;

namespace Csiusa.Operations.Core.Notifications;

public static class SendBookingRequestedEmailHandler
{
    public static void Configure(HandlerChain chain) => chain.RetryThenPark();

    public static Task Handle(BookingRequested requested, IEmailSender email, CancellationToken cancellationToken) =>
        email.SendAsync(
            BookingEmail.To(requested.CustomerId, "We received your booking request",
                $"{requested.ServiceName} at {requested.OrganizationName}. We will tell you when it is confirmed.",
                requested.StartsAt, requested.EndsAt, requested.BookingId),
            cancellationToken);
}
