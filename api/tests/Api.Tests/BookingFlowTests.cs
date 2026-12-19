using System.Net;
using System.Net.Http.Json;
using Csiusa.Booking.Infra.Contracts;
using Csiusa.IntegrationEvents.Booking;
using Wolverine;
using Wolverine.Tracking;

namespace Csiusa.Api.Tests;

public sealed class BookingFlowTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Confirming_a_booking_stores_it_and_sends_a_confirmation_email()
    {
        var client = factory.CreateClient();
        var request = NewBookingRequest();

        HttpResponseMessage? response = null;
        var session = await factory.Services.TrackActivity()
            .Timeout(TimeSpan.FromSeconds(30))
            .ExecuteAndWaitAsync((Func<IMessageContext, Task>)(async _ =>
                response = await client.PostAsJsonAsync("/bookings", request)));

        Assert.Equal(HttpStatusCode.Created, response!.StatusCode);
        Assert.Single(session.Sent.MessagesOf<BookingConfirmed>());
        Assert.Equal(request.BookingId, session.Executed.SingleMessage<BookingConfirmed>().BookingId);
        Assert.Single(factory.Emails.Sent, e => e.Body.Contains(request.BookingId.ToString(), StringComparison.Ordinal));

        var stored = await client.GetFromJsonAsync<BookingResponse>($"/bookings/{request.BookingId}");
        Assert.Equal(request.CustomerId, stored!.CustomerId);
    }

    [Fact]
    public async Task A_booking_that_fails_to_save_publishes_nothing()
    {
        var client = factory.CreateClient();
        var request = NewBookingRequest();
        await factory.Services.TrackActivity()
            .Timeout(TimeSpan.FromSeconds(30))
            .ExecuteAndWaitAsync((Func<IMessageContext, Task>)(async _ =>
                await client.PostAsJsonAsync("/bookings", request)));

        // Same BookingId again: the insert fails at commit, so the Outbox row rolls back with it.
        HttpResponseMessage? duplicate = null;
        var session = await factory.Services.TrackActivity()
            .Timeout(TimeSpan.FromSeconds(30))
            .DoNotAssertOnExceptionsDetected()
            .ExecuteAndWaitAsync((Func<IMessageContext, Task>)(async _ =>
                duplicate = await client.PostAsJsonAsync("/bookings", request)));

        Assert.Equal(HttpStatusCode.InternalServerError, duplicate!.StatusCode);
        Assert.Empty(session.Sent.MessagesOf<BookingConfirmed>());
        Assert.Single(factory.Emails.Sent, e => e.Body.Contains(request.BookingId.ToString(), StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_booking_breaking_several_rules_is_rejected_with_every_broken_rule()
    {
        var startsAt = DateTimeOffset.UtcNow.AddDays(-1);
        var request = new ConfirmBookingRequest(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            startsAt, startsAt.AddHours(9));

        var response = await factory.CreateClient().PostAsJsonAsync("/bookings", request);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Booking.StartsInThePast", body, StringComparison.Ordinal);
        Assert.Contains("Booking.TimeSlot.TooLong", body, StringComparison.Ordinal);
        Assert.DoesNotContain("Booking.TimeSlot.EndsBeforeStart", body, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/identity")]
    [InlineData("/operations")]
    [InlineData("/health")]
    public async Task Module_and_health_endpoints_respond(string path)
    {
        var response = await factory.CreateClient().GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static ConfirmBookingRequest NewBookingRequest()
    {
        var startsAt = DateTimeOffset.UtcNow.AddDays(1);
        return new ConfirmBookingRequest(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            startsAt, startsAt.AddMinutes(30));
    }
}
