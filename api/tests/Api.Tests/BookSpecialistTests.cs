using System.Net;
using System.Net.Http.Json;
using Csiusa.Booking.Infra.Contracts;
using Csiusa.Booking.Infra.DAL;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Csiusa.Api.Tests;

public sealed class BookSpecialistTests(ApiFactory factory) : ApiTest(factory)
{
    [Fact]
    public async Task Of_many_customers_who_want_the_same_time_at_once_one_gets_it()
    {
        var client = Factory.CreateClient();
        var salon = await Salon.OpenAsync(client);

        var responses = await Task.WhenAll(
            Enumerable.Range(0, 8).Select(_ => client.PostAsJsonAsync(salon.Bookings, salon.NewBooking())));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        foreach (var refused in responses.Where(response => response.StatusCode != HttpStatusCode.Created))
        {
            await refused.AssertConflictAsync("Booking.TimeTaken");
        }

        Assert.Single((await GetWeekAsync(client, salon)).Bookings);
    }

    // The safety net on its own, with the use case out of the way.
    [Fact]
    public async Task The_database_refuses_two_bookings_of_one_specialist_at_once()
    {
        var client = Factory.CreateClient();
        var salon = await Salon.OpenAsync(client);
        await salon.BookAsync(client);
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BookingDbContext>();

        var overlapping = await Assert.ThrowsAsync<PostgresException>(() => db.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO booking.bookings ("Id", "OrganizationId", "CustomerId", "SpecialistId", "ServiceId", "CreatedAt", "Status", "StartsAt", "EndsAt")
            SELECT gen_random_uuid(), "OrganizationId", "CustomerId", "SpecialistId", "ServiceId", "CreatedAt", "Status",
                "StartsAt" + interval '15 minutes', "EndsAt" + interval '15 minutes'
            FROM booking.bookings
            """));

        Assert.Equal("EX_bookings_one_at_a_time", overlapping.ConstraintName);
    }

    [Fact]
    public async Task Free_times_are_public_and_shrink_with_every_booking()
    {
        var client = Factory.CreateClient();
        var salon = await Salon.OpenAsync(client);
        var visitor = Factory.CreateClient();
        visitor.DefaultRequestHeaders.Authorization = null;

        var before = await GetFreeTimesAsync(visitor, salon);
        await salon.BookAsync(client);
        var after = await GetFreeTimesAsync(visitor, salon);

        Assert.True(before.IsConfirmed);
        // It is Monday 11:00 there, so the first is right now, and the last leaves half an hour until 17:00 on Friday.
        Assert.Equal(ApiFactory.Now, before.Times[0]);
        Assert.Equal(new DateTimeOffset(2030, 1, 11, 16, 30, 0, TimeSpan.FromHours(2)), before.Times[^1]);
        Assert.Equal([Salon.Tomorrow.AddMinutes(-15), Salon.Tomorrow, Salon.Tomorrow.AddMinutes(15)], before.Times.Except(after.Times));
    }

    [Fact]
    public async Task Without_a_specialist_the_free_times_are_those_of_anyone_who_performs_the_service()
    {
        var client = Factory.CreateClient();
        var salon = await Salon.OpenAsync(client);
        var bogdan = await client.AddSpecialistAsync(salon.Id, "Bogdan", salon.Haircut);
        var trainee = await client.AddSpecialistAsync(salon.Id, "Trainee");
        await client.SetHoursAsync(salon.Id, Salon.Week, bogdan, Salon.WorkingDays(16, 18));
        await client.SetHoursAsync(salon.Id, Salon.Week, trainee, Salon.WorkingDays(18, 20));

        var anyone = await client.GetFromJsonAsync<FreeTimesResponse>(
            $"/organizations/{salon.Id}/weeks/{Salon.Week}/free-times?serviceId={salon.Haircut}");

        Assert.Equal(new DateTimeOffset(2030, 1, 11, 17, 30, 0, TimeSpan.FromHours(2)), anyone!.Times[^1]);
        Assert.Equal(anyone.Times.Distinct().Order(), anyone.Times);
    }

    [Fact]
    public async Task A_specialist_can_only_be_booked_for_what_they_do_when_they_work()
    {
        var client = Factory.CreateClient();
        var salon = await Salon.OpenAsync(client);
        var trainee = await client.AddSpecialistAsync(salon.Id, "Trainee");
        var request = salon.NewBooking();

        await (await client.PostAsJsonAsync(salon.Bookings, request with { SpecialistId = trainee }))
            .AssertConflictAsync("Booking.ServiceNotPerformed");
        await (await client.PostAsJsonAsync(salon.Bookings, request with { StartsAt = request.StartsAt.AddHours(8) }))
            .AssertConflictAsync("Booking.OutsideHours");
        await (await client.PostAsJsonAsync(salon.Bookings, request with { StartsAt = request.StartsAt.AddDays(7) }))
            .AssertConflictAsync("WorkWeek.NotConfirmed");
    }

    [Fact]
    public async Task An_organization_that_hides_its_specialists_is_booked_with_whoever_is_free()
    {
        var client = Factory.CreateClient();
        var salon = await Salon.OpenAsync(client);
        await client.PutAsJsonAsync(salon.Manage, new UpdateOrganizationRequest("Salon Ana", IsActive: true, ShowsSpecialists: false));

        var booking = await salon.BookAsync(client, salon.NewRequest());

        Assert.Equal(("Confirmed", salon.Ana), (booking.Status, booking.SpecialistId!.Value));
        await (await client.PostAsJsonAsync(salon.Bookings, salon.NewRequest())).AssertConflictAsync("Booking.NobodyFree");
    }

    [Fact]
    public async Task What_is_inactive_or_elsewhere_cannot_be_booked()
    {
        var client = Factory.CreateClient();
        var salon = await Salon.OpenAsync(client);
        var other = await Salon.OpenAsync(client);
        var request = salon.NewBooking();

        Assert.Equal(HttpStatusCode.NotFound, await BookAsync(request with { SpecialistId = other.Ana }));
        Assert.Equal(HttpStatusCode.NotFound, await BookAsync(request with { ServiceId = other.Haircut }));

        await client.PutAsJsonAsync($"{salon.Manage}/services/{salon.Haircut}", new UpdateServiceRequest("Haircut", true, IsActive: false));
        Assert.Equal(HttpStatusCode.NotFound, await BookAsync(request));

        await client.PutAsJsonAsync(salon.Manage, new UpdateOrganizationRequest("Salon Ana", IsActive: false));
        await (await client.PostAsJsonAsync(salon.Bookings, request)).AssertConflictAsync("Organization.Inactive");

        async Task<HttpStatusCode> BookAsync(BookRequest booking) => (await client.PostAsJsonAsync(salon.Bookings, booking)).StatusCode;
    }

    [Fact]
    public async Task A_customer_sees_their_bookings_everywhere_also_of_a_service_deleted_since()
    {
        var client = Factory.CreateClient();
        var salon = await Salon.OpenAsync(client);
        var other = await Salon.OpenAsync(client);
        var later = await other.BookAsync(client, other.NewBooking() with { StartsAt = Salon.Tomorrow.AddHours(1) });
        var sooner = await salon.BookAsync(client);
        await client.DeleteAsync($"{salon.Manage}/services/{salon.Haircut}");

        Assert.Equal([sooner, later], (await client.GetFromJsonAsync<BookingResponse[]>("/bookings"))!);
        Assert.Equal([sooner], (await GetWeekAsync(client, salon)).Bookings);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"{salon.Bookings}/{later.Id}")).StatusCode);
    }

    private static async Task<FreeTimesResponse> GetFreeTimesAsync(HttpClient client, Salon salon) =>
        (await client.GetFromJsonAsync<FreeTimesResponse>(
            $"/organizations/{salon.Id}/weeks/{Salon.Week}/free-times?serviceId={salon.Haircut}&specialistId={salon.Ana}"))!;

    private static async Task<WorkWeekResponse> GetWeekAsync(HttpClient client, Salon salon) =>
        (await client.GetFromJsonAsync<WorkWeekResponse>($"{salon.Manage}/weeks/{Salon.Week}"))!;
}
