using Csiusa.IntegrationEvents.Booking;
using Wolverine.Tracking;

namespace Csiusa.Api.Tests.Handlers;

// Operations' BookingConfirmed handler through Wolverine: the event published as Booking's Outbox publishes it,
// handled from its durable local queue.
public sealed class SendBookingConfirmationEmailTests(ApiFactory factory) : ApiTest(factory)
{
    [Fact]
    public async Task BookingConfirmed_sends_the_customer_one_email_naming_the_booking()
    {
        var startsAt = ApiFactory.Now.AddDays(1);
        var confirmed = new BookingConfirmed(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            startsAt, startsAt.AddMinutes(30));

        await Factory.Services.TrackActivity()
            .Timeout(TimeSpan.FromSeconds(30))
            .PublishMessageAndWaitAsync(confirmed);

        var email = Assert.Single(Factory.Emails.Sent);
        Assert.Equal($"customer:{confirmed.CustomerId}", email.To);
        Assert.Contains(confirmed.BookingId.ToString(), email.Body, StringComparison.Ordinal);
    }
}
