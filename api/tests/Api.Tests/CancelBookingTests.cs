using System.Net;
using System.Net.Http.Json;
using Csiusa.Booking.Infra.Contracts;

namespace Csiusa.Api.Tests;

// Cancelling one Booking, by its Customer or by the Organization. UnavailabilityTests has the changes that cancel several.
public sealed class CancelBookingTests(ApiFactory factory) : ApiTest(factory)
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_customer_and_the_organization_can_cancel_which_frees_the_time(bool byCustomer)
    {
        var client = Factory.CreateClient();
        var salon = await Salon.OpenAsync(client);
        var booking = await salon.BookAsync(client);
        var path = $"{(byCustomer ? salon.Bookings : $"{salon.Manage}/bookings")}/{booking.Id}/cancel";

        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync(path, null)).StatusCode);

        Assert.Equal("Cancelled", (await client.GetFromJsonAsync<BookingResponse>($"{salon.Bookings}/{booking.Id}"))!.Status);
        await (await client.PostAsync(path, null)).AssertConflictAsync("Booking.AlreadyClosed");
        await salon.BookAsync(client);
    }

    [Fact]
    public async Task A_request_can_be_cancelled_too()
    {
        var client = Factory.CreateClient();
        var salon = await Salon.OpenAsync(client, isWeekConfirmed: false);
        var request = await salon.BookAsync(client, salon.NewRequest());

        Assert.Equal(HttpStatusCode.NoContent, (await client.PostAsync($"{salon.Bookings}/{request.Id}/cancel", null)).StatusCode);

        await salon.BookAsync(client, salon.NewRequest());
    }

    [Fact]
    public async Task A_booking_cannot_be_cancelled_once_it_starts()
    {
        var client = Factory.CreateClient();
        var salon = await Salon.OpenAsync(client);
        var booking = await salon.BookAsync(client);
        Factory.Clock.Advance(TimeSpan.FromDays(1));

        await (await client.PostAsync($"{salon.Bookings}/{booking.Id}/cancel", null)).AssertConflictAsync("Booking.AlreadyStarted");
    }

    [Fact]
    public async Task Another_customer_s_booking_is_not_found()
    {
        var client = Factory.CreateClient();
        var salon = await Salon.OpenAsync(client);
        var booking = await salon.BookAsync(client);
        var bogdan = Factory.CreateClient();
        bogdan.DefaultRequestHeaders.Authorization = new("Bearer", TestTokens.Create("auth0|bogdan"));
        var path = $"{salon.Bookings}/{booking.Id}/cancel";

        Assert.Equal(HttpStatusCode.NotFound, (await bogdan.PostAsync(path, null)).StatusCode);
        await (await Salon.OpenAsync(bogdan)).BookAsync(bogdan);
        Assert.Equal(HttpStatusCode.NotFound, (await bogdan.PostAsync(path, null)).StatusCode);

        Assert.Equal("Confirmed", (await client.GetFromJsonAsync<BookingResponse>($"{salon.Bookings}/{booking.Id}"))!.Status);
    }
}
