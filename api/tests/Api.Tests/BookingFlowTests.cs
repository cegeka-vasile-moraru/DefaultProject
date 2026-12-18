using System.Net;
using System.Net.Http.Json;
using Csiusa.Booking.Infra.Contracts;

namespace Csiusa.Api.Tests;

public sealed class BookingFlowTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Confirming_a_booking_stores_it()
    {
        var client = factory.CreateClient();
        var startsAt = DateTimeOffset.UtcNow.AddDays(1);
        var request = new ConfirmBookingRequest(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            startsAt, startsAt.AddMinutes(30));

        var response = await client.PostAsJsonAsync("/bookings", request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var stored = await client.GetFromJsonAsync<BookingResponse>($"/bookings/{request.BookingId}");
        Assert.NotNull(stored);
        Assert.Equal(request.CustomerId, stored.CustomerId);
        Assert.Equal(request.SpecialistId, stored.SpecialistId);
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
