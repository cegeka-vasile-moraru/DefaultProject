using System.Net;
using System.Net.Http.Json;
using Csiusa.Booking.Application.Bookings;
using Csiusa.Booking.Infra.Contracts;
using Csiusa.Booking.Infra.DAL;
using Csiusa.IntegrationEvents.Booking;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Wolverine;
using Wolverine.Tracking;

namespace Csiusa.Api.Tests;

public sealed class RequestBookingTests(ApiFactory factory) : ApiTest(factory)
{
    [Fact]
    public async Task A_request_is_confirmed_with_the_week_and_only_then_names_the_specialist()
    {
        var client = Factory.CreateClient();
        var salon = await Salon.OpenAsync(client, isWeekConfirmed: false);

        var requested = await salon.BookAsync(client, salon.NewRequest());
        Assert.Equal(("Requested", null, null), (requested.Status, requested.SpecialistId, requested.SpecialistName));

        var session = await Factory.Services.TrackActivity()
            .Timeout(TimeSpan.FromSeconds(30))
            .ExecuteAndWaitAsync((Func<IMessageContext, Task>)(async _ => await client.ConfirmWeekAsync(salon.Id, Salon.Week)));

        var confirmed = await GetAsync(client, salon, requested.Id);
        Assert.Equal(("Confirmed", salon.Ana, "Ana"), (confirmed.Status, confirmed.SpecialistId!.Value, confirmed.SpecialistName));
        Assert.Equal(requested.Id, session.Executed.SingleMessage<BookingConfirmed>().BookingId);
        Assert.Single(Factory.Emails.Sent);
    }

    [Fact]
    public async Task No_more_customers_can_request_a_time_than_there_are_specialists()
    {
        var client = Factory.CreateClient();
        var salon = await Salon.OpenAsync(client, isWeekConfirmed: false);
        var bogdan = await client.AddSpecialistAsync(salon.Id, "Bogdan", salon.Haircut);
        await client.SetHoursAsync(salon.Id, Salon.Week, bogdan, Salon.WorkingDays(9, 17));

        var responses = await Task.WhenAll(
            Enumerable.Range(0, 6).Select(_ => client.PostAsJsonAsync(salon.Bookings, salon.NewRequest())));

        Assert.Equal(2, responses.Count(response => response.StatusCode == HttpStatusCode.Created));
        foreach (var refused in responses.Where(response => response.StatusCode != HttpStatusCode.Created))
        {
            await refused.AssertConflictAsync("Booking.NobodyFree");
        }

        var free = await client.GetFromJsonAsync<FreeTimesResponse>(FreeTimes(salon));
        Assert.False(free!.IsConfirmed);
        Assert.DoesNotContain(Salon.Tomorrow, free.Times);
        Assert.Contains(Salon.Tomorrow.AddMinutes(30), free.Times);
    }

    // Two requests that swap places overlap for a moment while they are saved: the constraint waits for the commit.
    [Fact]
    public async Task Requests_can_move_into_each_other_s_place_when_the_week_is_confirmed()
    {
        var client = Factory.CreateClient();
        var salon = await Salon.OpenAsync(client, isWeekConfirmed: false);
        var bogdan = await client.AddSpecialistAsync(salon.Id, "Bogdan", salon.Haircut);
        await client.SetHoursAsync(salon.Id, Salon.Week, bogdan, Salon.WorkingDays(9, 17));
        var first = await salon.BookAsync(client, salon.NewRequest());
        var second = await salon.BookAsync(client, salon.NewRequest() with { StartsAt = Salon.Tomorrow.AddMinutes(15) });

        // Tuesday from 11:00: Ana only from 11:15, Bogdan only until 11:30.
        var tuesday = Salon.Monday.AddDays(1);
        await client.SetHoursAsync(salon.Id, Salon.Week, salon.Ana, new HoursRange(tuesday, new TimeOnly(11, 15), new TimeOnly(17, 0)));
        await client.SetHoursAsync(salon.Id, Salon.Week, bogdan, new HoursRange(tuesday, new TimeOnly(9, 0), new TimeOnly(11, 30)));
        await client.ConfirmWeekAsync(salon.Id, Salon.Week);

        Assert.Equal((bogdan, salon.Ana), ((await GetAsync(client, salon, first.Id)).SpecialistId,
            (await GetAsync(client, salon, second.Id)).SpecialistId));
    }

    [Fact]
    public async Task A_request_that_fits_nobody_waits_for_the_organization_to_assign_or_decline_it()
    {
        var client = Factory.CreateClient();
        var salon = await Salon.OpenAsync(client, isWeekConfirmed: false);
        var first = await salon.BookAsync(client, salon.NewRequest());
        var second = await salon.BookAsync(client, salon.NewRequest() with { StartsAt = Salon.Tomorrow.AddHours(1) });
        await (await AssignAsync(client, salon, first.Id, salon.Ana)).AssertConflictAsync("WorkWeek.NotConfirmed");
        await client.SetHoursAsync(salon.Id, Salon.Week, salon.Ana);
        await client.ConfirmWeekAsync(salon.Id, Salon.Week);
        Assert.Equal("Requested", (await GetAsync(client, salon, first.Id)).Status);

        await (await AssignAsync(client, salon, first.Id, salon.Ana)).AssertConflictAsync("Booking.OutsideHours");
        await client.SetHoursAsync(salon.Id, Salon.Week, salon.Ana, Salon.WorkingDays(9, 17));
        Assert.Equal(HttpStatusCode.NoContent, (await AssignAsync(client, salon, first.Id, salon.Ana)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await DeclineAsync(client, salon, second.Id)).StatusCode);

        Assert.Equal(["Confirmed", "Declined"],
            [(await GetAsync(client, salon, first.Id)).Status, (await GetAsync(client, salon, second.Id)).Status]);
        await (await DeclineAsync(client, salon, first.Id)).AssertConflictAsync("Booking.NotRequested");
    }

    [Fact]
    public async Task A_specialist_is_named_only_in_a_confirmed_week_and_left_out_only_before()
    {
        var client = Factory.CreateClient();
        var confirmed = await Salon.OpenAsync(client);
        var unconfirmed = await Salon.OpenAsync(client, isWeekConfirmed: false);
        var colouring = await client.AddServiceAsync(unconfirmed.Id, "Colouring");

        await (await client.PostAsJsonAsync(confirmed.Bookings, confirmed.NewRequest())).AssertConflictAsync("Booking.SpecialistRequired");
        await (await client.PostAsJsonAsync(unconfirmed.Bookings, unconfirmed.NewBooking())).AssertConflictAsync("WorkWeek.NotConfirmed");
        await (await client.GetAsync($"{FreeTimes(unconfirmed)}&specialistId={unconfirmed.Ana}")).AssertConflictAsync("WorkWeek.NotConfirmed");
        await (await client.GetAsync(FreeTimes(unconfirmed with { Haircut = colouring }))).AssertConflictAsync("Booking.ServiceNotDefault");
    }

    [Fact]
    public async Task A_request_of_another_organization_is_not_found()
    {
        var client = Factory.CreateClient();
        var salon = await Salon.OpenAsync(client, isWeekConfirmed: false);
        var other = await Salon.OpenAsync(client, isWeekConfirmed: false);
        var request = await salon.BookAsync(client, salon.NewRequest());

        Assert.Equal(HttpStatusCode.NotFound, (await DeclineAsync(client, other, request.Id)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await AssignAsync(client, other, request.Id, other.Ana)).StatusCode);
    }

    // The tests' clock does not drive Wolverine's, so this looks at what is scheduled and then runs it.
    [Fact]
    public async Task A_request_is_declined_when_it_starts_unanswered()
    {
        var client = Factory.CreateClient();
        var salon = await Salon.OpenAsync(client, isWeekConfirmed: false);
        var request = await salon.BookAsync(client, salon.NewRequest());

        Assert.Equal(Salon.Tomorrow, await ScheduledDeclineAsync());
        var command = new DeclineUnansweredBooking(salon.Id, request.Id);
        await Factory.Services.TrackActivity().Timeout(TimeSpan.FromSeconds(30)).InvokeMessageAndWaitAsync(command);
        Assert.Equal("Declined", (await GetAsync(client, salon, request.Id)).Status);

        // One that was answered meanwhile stays as it is.
        var answered = await salon.BookAsync(client, salon.NewRequest());
        await client.ConfirmWeekAsync(salon.Id, Salon.Week);
        await Factory.Services.TrackActivity().Timeout(TimeSpan.FromSeconds(30))
            .InvokeMessageAndWaitAsync(command with { BookingId = answered.Id });
        Assert.Equal("Confirmed", (await GetAsync(client, salon, answered.Id)).Status);
    }

    private static string FreeTimes(Salon salon) =>
        $"/organizations/{salon.Id}/weeks/{Salon.Week}/free-times?serviceId={salon.Haircut}";

    private static async Task<BookingResponse> GetAsync(HttpClient client, Salon salon, Guid id) =>
        (await client.GetFromJsonAsync<BookingResponse>($"{salon.Bookings}/{id}"))!;

    private static Task<HttpResponseMessage> AssignAsync(HttpClient client, Salon salon, Guid id, Guid specialist) =>
        client.PostAsJsonAsync($"{salon.Manage}/bookings/{id}/assign", new AssignSpecialistRequest(specialist));

    private static Task<HttpResponseMessage> DeclineAsync(HttpClient client, Salon salon, Guid id) =>
        client.PostAsync($"{salon.Manage}/bookings/{id}/decline", null);

    private async Task<DateTimeOffset> ScheduledDeclineAsync()
    {
        using var scope = Factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<BookingDbContext>().Database
            .SqlQuery<DateTimeOffset>($"""
                SELECT execution_time AS "Value" FROM wolverine.wolverine_incoming_envelopes
                WHERE status = 'Scheduled' AND message_type = 'booking.decline-unanswered'
                """)
            .SingleAsync();
    }
}
