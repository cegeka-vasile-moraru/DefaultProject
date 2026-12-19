using System.Net;
using System.Net.Http.Json;
using Csiusa.Booking.Infra.Contracts;
using Microsoft.AspNetCore.Http;
using Wolverine;
using Wolverine.Tracking;

namespace Csiusa.Api.Tests;

public sealed class BookingValidationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task A_booking_that_ends_before_it_starts_is_rejected_and_publishes_nothing()
    {
        var client = factory.CreateClient();
        var startsAt = DateTimeOffset.UtcNow.AddDays(1);
        var request = new ConfirmBookingRequest(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            startsAt, startsAt.AddMinutes(-30));

        HttpResponseMessage? response = null;
        var session = await factory.Services.TrackActivity()
            .Timeout(TimeSpan.FromSeconds(30))
            .ExecuteAndWaitAsync((Func<IMessageContext, Task>)(async _ =>
                response = await client.PostAsJsonAsync("/bookings", request)));

        Assert.Equal(HttpStatusCode.BadRequest, response!.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        Assert.Contains("Booking.TimeSlot.EndsBeforeStart", problem!.Errors.Keys);

        // Neither the integration event nor the handler's ErrorOr result may leave the handler as a message.
        Assert.Empty(session.Sent.AllMessages());
        Assert.Empty(session.NoRoutes.AllMessages());

        var stored = await client.GetAsync($"/bookings/{request.BookingId}");
        Assert.Equal(HttpStatusCode.NotFound, stored.StatusCode);
    }

    // ConfirmBookingValidator runs before the handler; each failure is keyed by the JSON field it is about.
    [Fact]
    public async Task A_booking_missing_its_customer_and_specialist_fails_its_validator_and_publishes_nothing()
    {
        var client = factory.CreateClient();
        var startsAt = DateTimeOffset.UtcNow.AddDays(1);
        var request = new ConfirmBookingRequest(Guid.NewGuid(), Guid.Empty, Guid.Empty, Guid.NewGuid(),
            startsAt, startsAt.AddHours(1));

        HttpResponseMessage? response = null;
        var session = await factory.Services.TrackActivity()
            .Timeout(TimeSpan.FromSeconds(30))
            .ExecuteAndWaitAsync((Func<IMessageContext, Task>)(async _ =>
                response = await client.PostAsJsonAsync("/bookings", request)));

        Assert.Equal(HttpStatusCode.BadRequest, response!.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        Assert.Equal(["customerId", "specialistId"], problem!.Errors.Keys.Order(StringComparer.Ordinal));
        Assert.Equal("/bookings", problem.Instance);

        Assert.Empty(session.Sent.AllMessages());
        Assert.Empty(session.NoRoutes.AllMessages());

        var stored = await client.GetAsync($"/bookings/{request.BookingId}");
        Assert.Equal(HttpStatusCode.NotFound, stored.StatusCode);
    }
}
