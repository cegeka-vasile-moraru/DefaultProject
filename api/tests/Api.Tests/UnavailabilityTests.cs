using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Csiusa.Booking.Infra.Contracts;

namespace Csiusa.Api.Tests;

// Changes that Bookings stand in the way of: the first call lists them and changes nothing, the same call with
// cancelBookings goes on.
public sealed class UnavailabilityTests(ApiFactory factory) : ApiTest(factory)
{
    [Fact]
    public async Task Taking_hours_away_affects_only_the_bookings_in_them()
    {
        var client = Factory.CreateClient();
        var salon = await Salon.OpenAsync(client);
        var morning = await salon.BookAsync(client);
        var afternoon = await salon.BookAsync(client, salon.NewBooking() with { StartsAt = Salon.Tomorrow.AddHours(4) });
        var path = $"{salon.Manage}/weeks/{Salon.Week}/specialists/{salon.Ana}";
        var onlyMornings = new SetSpecialistHoursRequest(Salon.WorkingDays(9, 13));

        await AssertWouldCancelAsync(await client.PutAsJsonAsync(path, onlyMornings), afternoon);
        Assert.Equal("Confirmed", await StatusAsync(client, afternoon));
        Assert.Equal(new TimeOnly(17, 0), (await GetHoursAsync(client, salon))[0].To);

        var repeated = await client.PutAsJsonAsync(path, onlyMornings with { CancelBookings = true });

        Assert.Equal(HttpStatusCode.NoContent, repeated.StatusCode);
        Assert.Equal(["Confirmed", "Cancelled"], [await StatusAsync(client, morning), await StatusAsync(client, afternoon)]);
        Assert.Equal(new TimeOnly(13, 0), (await GetHoursAsync(client, salon))[0].To);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_specialist_who_leaves_takes_their_bookings_with_them(bool isDeleted)
    {
        var client = Factory.CreateClient();
        var salon = await Salon.OpenAsync(client);
        var booking = await salon.BookAsync(client);

        await AssertWouldCancelAsync(await LeaveAsync(client, salon, isDeleted, cancelBookings: false), booking);
        Assert.Equal("Confirmed", await StatusAsync(client, booking));
        Assert.Single((await client.GetFromJsonAsync<SpecialistResponse[]>($"/organizations/{salon.Id}/specialists"))!);

        var left = await LeaveAsync(client, salon, isDeleted, cancelBookings: true);

        Assert.Equal(HttpStatusCode.NoContent, left.StatusCode);
        Assert.Equal("Cancelled", await StatusAsync(client, booking));
        Assert.Empty((await client.GetFromJsonAsync<SpecialistResponse[]>($"/organizations/{salon.Id}/specialists"))!);
    }

    [Fact]
    public async Task Bookings_can_be_moved_to_another_specialist_first()
    {
        var client = Factory.CreateClient();
        var salon = await Salon.OpenAsync(client);
        var bogdan = await client.AddSpecialistAsync(salon.Id, "Bogdan", salon.Haircut);
        await client.SetHoursAsync(salon.Id, Salon.Week, bogdan, Salon.WorkingDays(9, 17));
        var booking = await salon.BookAsync(client);
        var overlapping = await salon.BookAsync(client, salon.NewBooking() with { StartsAt = Salon.Tomorrow.AddMinutes(30) });
        await salon.BookAsync(client, salon.NewBooking() with { SpecialistId = bogdan, StartsAt = Salon.Tomorrow.AddMinutes(45) });

        Assert.Equal(HttpStatusCode.NoContent, (await MoveToBogdanAsync(booking)).StatusCode);
        await (await MoveToBogdanAsync(overlapping)).AssertConflictAsync("Booking.TimeTaken");

        // Only what could not be moved is left to cancel.
        await AssertWouldCancelAsync(await LeaveAsync(client, salon, isDeleted: true, cancelBookings: false), overlapping);

        Task<HttpResponseMessage> MoveToBogdanAsync(BookingResponse toMove) =>
            client.PostAsJsonAsync($"{salon.Manage}/bookings/{toMove.Id}/assign", new AssignSpecialistRequest(bogdan));
    }

    [Fact]
    public async Task What_has_already_started_is_not_affected()
    {
        var client = Factory.CreateClient();
        var salon = await Salon.OpenAsync(client);
        var booking = await salon.BookAsync(client);
        Factory.Clock.Advance(TimeSpan.FromDays(1));

        Assert.Equal(HttpStatusCode.NoContent, (await LeaveAsync(client, salon, isDeleted: true, cancelBookings: false)).StatusCode);

        Assert.Equal("Confirmed", await StatusAsync(client, booking));
    }

    [Fact]
    public async Task A_request_held_by_who_leaves_moves_to_someone_else_or_waits_for_nobody()
    {
        var client = Factory.CreateClient();
        var salon = await Salon.OpenAsync(client, isWeekConfirmed: false);
        var request = await salon.BookAsync(client, salon.NewRequest());
        var bogdan = await client.AddSpecialistAsync(salon.Id, "Bogdan", salon.Haircut);
        await client.SetHoursAsync(salon.Id, Salon.Week, bogdan, Salon.WorkingDays(9, 17));

        Assert.Equal(HttpStatusCode.NoContent, (await LeaveAsync(client, salon, isDeleted: false, cancelBookings: false)).StatusCode);

        // Bogdan is the only one left, and holds it: nobody else can ask for this time.
        await (await client.PostAsJsonAsync(salon.Bookings, salon.NewRequest())).AssertConflictAsync("Booking.NobodyFree");
        Assert.Equal(HttpStatusCode.NoContent,
            (await LeaveAsync(client, salon with { Ana = bogdan }, isDeleted: true, cancelBookings: false)).StatusCode);
        Assert.Equal("Requested", await StatusAsync(client, request));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task An_organization_that_stops_cancels_its_bookings_and_requests(bool isDeleted)
    {
        var client = Factory.CreateClient();
        var salon = await Salon.OpenAsync(client);
        var booking = await salon.BookAsync(client);
        var request = await salon.BookAsync(client, salon.NewRequest() with { StartsAt = Salon.Tomorrow.AddDays(7) });

        await AssertWouldCancelAsync(await StopAsync(cancelBookings: false), booking, request);
        Assert.Equal(HttpStatusCode.NoContent, (await StopAsync(cancelBookings: true)).StatusCode);

        Assert.Equal(["Cancelled", "Cancelled"],
            (await client.GetFromJsonAsync<BookingResponse[]>("/bookings"))!.Select(mine => mine.Status));

        Task<HttpResponseMessage> StopAsync(bool cancelBookings) => isDeleted
            ? client.DeleteAsync($"{salon.Manage}?cancelBookings={cancelBookings}")
            : client.PutAsJsonAsync(salon.Manage, new UpdateOrganizationRequest("Salon Ana", IsActive: false, CancelBookings: cancelBookings));
    }

    // Whoever comes first, no Confirmed Booking is left with a Specialist who is gone.
    [Fact]
    public async Task A_booking_made_while_the_specialist_leaves_does_not_survive_unnoticed()
    {
        var client = Factory.CreateClient();
        var salon = await Salon.OpenAsync(client);

        var leaving = LeaveAsync(client, salon, isDeleted: false, cancelBookings: true);
        var booked = await Task.WhenAll(Enumerable.Range(0, 6).Select(step => client.PostAsJsonAsync(salon.Bookings,
            salon.NewBooking() with { StartsAt = Salon.Tomorrow.AddMinutes(30 * step) })));

        Assert.Equal(HttpStatusCode.NoContent, (await leaving).StatusCode);
        Assert.All(booked, response => Assert.Contains(response.StatusCode, new[] { HttpStatusCode.Created, HttpStatusCode.NotFound }));
        Assert.All((await client.GetFromJsonAsync<BookingResponse[]>("/bookings"))!, mine => Assert.Equal("Cancelled", mine.Status));
    }

    private static Task<HttpResponseMessage> LeaveAsync(HttpClient client, Salon salon, bool isDeleted, bool cancelBookings) => isDeleted
        ? client.DeleteAsync($"{salon.Manage}/specialists/{salon.Ana}?cancelBookings={cancelBookings}")
        : client.PutAsJsonAsync($"{salon.Manage}/specialists/{salon.Ana}",
            new UpdateSpecialistRequest("Ana", [salon.Haircut], IsActive: false, cancelBookings));

    private static async Task AssertWouldCancelAsync(HttpResponseMessage response, params BookingResponse[] bookings)
    {
        var problem = await response.AssertConflictAsync("Booking.WouldBeCancelled");
        var listed = Assert.IsType<JsonElement>(problem.Extensions["bookings"]);
        Assert.Equal(bookings, listed.Deserialize<BookingResponse[]>(JsonSerializerOptions.Web)!);
    }

    private static async Task<string> StatusAsync(HttpClient client, BookingResponse booking) =>
        (await client.GetFromJsonAsync<BookingResponse[]>("/bookings"))!.Single(mine => mine.Id == booking.Id).Status;

    private static async Task<IReadOnlyList<HoursRange>> GetHoursAsync(HttpClient client, Salon salon) =>
        (await client.GetFromJsonAsync<WorkWeekResponse>($"{salon.Manage}/weeks/{Salon.Week}"))!.Specialists.Single().Hours;
}
