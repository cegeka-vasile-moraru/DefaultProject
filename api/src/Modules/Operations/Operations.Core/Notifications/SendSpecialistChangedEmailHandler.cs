using Csiusa.IntegrationEvents.Booking;
using Wolverine.Runtime.Handlers;

namespace Csiusa.Operations.Core.Notifications;

public static class SendSpecialistChangedEmailHandler
{
    public static void Configure(HandlerChain chain) => chain.RetryThenPark();

    public static Task Handle(BookingSpecialistChanged changed, IEmailSender email, CancellationToken cancellationToken) =>
        email.SendAsync(
            BookingEmail.To(changed.CustomerId, "Your specialist changed",
                $"{changed.ServiceName} at {changed.OrganizationName}, now with {changed.SpecialistName}",
                changed.StartsAt, changed.EndsAt, changed.BookingId),
            cancellationToken);
}
