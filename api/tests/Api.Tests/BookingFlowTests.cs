using System.Net;
using System.Net.Http.Json;
using DefaultProject.Modules.Booking.Application;
using DefaultProject.Modules.Booking.Contracts;
using Wolverine.Tracking;

namespace DefaultProject.Api.Tests;

public sealed class BookingFlowTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Confirming_a_booking_stores_it_and_publishes_BookingConfirmed()
    {
        var client = factory.CreateClient();
        var startsAt = DateTimeOffset.UtcNow.AddDays(1);
        var command = new ConfirmBooking(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            startsAt, startsAt.AddMinutes(30));

        HttpResponseMessage? response = null;
        var session = await factory.Services.TrackActivity()
            .Timeout(TimeSpan.FromSeconds(30))
            .ExecuteAndWaitAsync((Func<Wolverine.IMessageContext, Task>)(async _ =>
                response = await client.PostAsJsonAsync("/bookings", command)));

        Assert.Equal(HttpStatusCode.Created, response!.StatusCode);

        var confirmed = session.Executed.SingleMessage<BookingConfirmed>();
        Assert.Equal(command.BookingId, confirmed.BookingId);

        var stored = await client.GetAsync($"/bookings/{command.BookingId}");
        Assert.Equal(HttpStatusCode.OK, stored.StatusCode);
    }

    [Theory]
    [InlineData("/users")]
    [InlineData("/admin")]
    [InlineData("/health")]
    public async Task Module_and_health_endpoints_respond(string path)
    {
        var response = await factory.CreateClient().GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
