using Csiusa.IntegrationEvents.Booking;
using Wolverine.Tracking;

namespace Csiusa.Api.Tests.Handlers;

// Operations' handlers for what happens to a Booking, through Wolverine: each event published as Booking's Outbox
// publishes it, handled from its durable local queue.
public sealed class BookingEmailTests(ApiFactory factory) : ApiTest(factory)
{
    private static readonly Guid BookingId = new("44444444-4444-4444-4444-444444444444");
    private static readonly Guid CustomerId = new("11111111-1111-1111-1111-111111111111");
    private static readonly DateTimeOffset StartsAt = new(2030, 1, 8, 11, 0, 0, TimeSpan.FromHours(2));
    private static readonly DateTimeOffset EndsAt = StartsAt.AddMinutes(30);

    public static TheoryData<object, string, string> Emails => new()
    {
        {
            new BookingRequested(BookingId, CustomerId, "Salon Ana", "Haircut", StartsAt, EndsAt),
            "We received your booking request", "Haircut at Salon Ana. We will tell you when it is confirmed."
        },
        {
            new BookingConfirmed(BookingId, CustomerId, "Salon Ana", "Haircut", "Bogdan", StartsAt, EndsAt),
            "Your booking is confirmed", "Haircut with Bogdan at Salon Ana"
        },
        {
            new BookingDeclined(BookingId, CustomerId, "Salon Ana", "Haircut", StartsAt, EndsAt),
            "We can't take your booking", "Haircut at Salon Ana"
        },
        {
            new BookingCancelled(BookingId, CustomerId, "Salon Ana", "Haircut", StartsAt, EndsAt),
            "Your booking is cancelled", "Haircut at Salon Ana"
        },
        {
            new BookingSpecialistChanged(BookingId, CustomerId, "Salon Ana", "Haircut", "Bogdan", StartsAt, EndsAt),
            "Your specialist changed", "Haircut at Salon Ana, now with Bogdan"
        },
    };

    [Theory]
    [MemberData(nameof(Emails))]
    public async Task Each_event_sends_the_customer_one_email_in_local_time(object integrationEvent, string subject, string booked)
    {
        await Factory.Services.TrackActivity()
            .Timeout(TimeSpan.FromSeconds(30))
            .PublishMessageAndWaitAsync(integrationEvent);

        var email = Assert.Single(Factory.Emails.Sent);
        Assert.Equal(($"customer:{CustomerId}", subject), (email.To, email.Subject));
        Assert.Equal($"{booked}\nTuesday, 8 January 2030, 11:00 to 11:30\nBooking {BookingId}", email.Body);
    }
}
