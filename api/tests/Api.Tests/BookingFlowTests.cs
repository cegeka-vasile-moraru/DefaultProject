using System.Net;
using System.Net.Http.Json;
using Csiusa.Booking.Infra.Contracts;
using Csiusa.IntegrationEvents.Booking;
using Wolverine;
using Wolverine.Tracking;

namespace Csiusa.Api.Tests;

public sealed class BookingFlowTests(ApiFactory factory) : ApiTest(factory)
{
    [Fact]
    public async Task Booking_a_specialist_stores_it_and_sends_a_confirmation_email()
    {
        var client = Factory.CreateClient();
        var salon = await Salon.OpenAsync(client);
        var request = salon.NewBooking();

        HttpResponseMessage? response = null;
        var session = await Factory.Services.TrackActivity()
            .Timeout(TimeSpan.FromSeconds(30))
            .ExecuteAndWaitAsync((Func<IMessageContext, Task>)(async _ =>
                response = await client.PostAsJsonAsync(salon.Bookings, request)));

        Assert.Equal(HttpStatusCode.Created, response!.StatusCode);
        Assert.Single(session.Sent.MessagesOf<BookingConfirmed>());
        Assert.Equal(request.BookingId, session.Executed.SingleMessage<BookingConfirmed>().BookingId);
        Assert.Single(Factory.Emails.Sent, e => e.Body.Contains(request.BookingId.ToString(), StringComparison.Ordinal));

        var stored = await client.GetFromJsonAsync<BookingResponse>(response.Headers.Location);
        Assert.Equal(("Salon Ana", "Haircut", 250m, "MDL", "Ana"),
            (stored!.OrganizationName, stored.ServiceName, stored.Price, stored.Currency, stored.SpecialistName));
        Assert.Equal((Salon.Tomorrow, Salon.Tomorrow.AddMinutes(30)), (stored.StartsAt, stored.EndsAt));
        Assert.Equal(TimeSpan.FromHours(2), stored.StartsAt.Offset);
    }

    // Another time, so no rule refuses it: only the insert fails, at commit, and the Outbox row rolls back with it.
    [Fact]
    public async Task A_booking_that_fails_to_save_publishes_nothing()
    {
        var client = Factory.CreateClient();
        var salon = await Salon.OpenAsync(client);
        var request = salon.NewBooking();
        await Factory.Services.TrackActivity()
            .Timeout(TimeSpan.FromSeconds(30))
            .ExecuteAndWaitAsync((Func<IMessageContext, Task>)(async _ => await salon.BookAsync(client, request)));

        HttpResponseMessage? duplicate = null;
        var session = await Factory.Services.TrackActivity()
            .Timeout(TimeSpan.FromSeconds(30))
            .DoNotAssertOnExceptionsDetected()
            .ExecuteAndWaitAsync((Func<IMessageContext, Task>)(async _ =>
                duplicate = await client.PostAsJsonAsync(salon.Bookings, request with { StartsAt = request.StartsAt.AddHours(1) })));

        Assert.Equal(HttpStatusCode.InternalServerError, duplicate!.StatusCode);
        Assert.Empty(session.Sent.MessagesOf<BookingConfirmed>());
        Assert.Single(Factory.Emails.Sent, e => e.Body.Contains(request.BookingId.ToString(), StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("/identity")]
    [InlineData("/operations")]
    [InlineData("/health")]
    public async Task Module_and_health_endpoints_respond(string path)
    {
        var response = await Factory.CreateClient().GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
