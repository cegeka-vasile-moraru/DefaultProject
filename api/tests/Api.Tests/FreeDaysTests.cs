using System.Net;
using System.Net.Http.Json;
using Csiusa.Booking.Infra.Contracts;

namespace Csiusa.Api.Tests;

public sealed class FreeDaysTests(ApiFactory factory) : ApiTest(factory)
{
    [Fact]
    public async Task Every_day_that_can_be_booked_is_public_and_names_who_can_be_chosen_at_each_time()
    {
        var client = Factory.CreateClient();
        var salon = await Salon.OpenAsync(client);
        var bogdan = await client.AddSpecialistAsync(salon.Id, "Bogdan", salon.Haircut);
        await client.SetHoursAsync(salon.Id, Salon.Week, bogdan, Salon.WorkingDays(16, 18));
        await salon.BookAsync(client);
        var visitor = Factory.CreateClient();
        visitor.DefaultRequestHeaders.Authorization = null;

        var days = await GetAsync(visitor, salon);

        // Eight weeks from today, Monday, also the weekends without a free time.
        Assert.Equal(Enumerable.Range(0, 57).Select(Salon.Monday.AddDays), days.Select(day => day.Date));
        Assert.Equal(ApiFactory.Now, days[0].Times[0].StartsAt);
        Assert.Empty(days[5].Times);

        var tuesday = days[1].Times.ToDictionary(time => time.StartsAt, time => time.SpecialistIds);
        Assert.DoesNotContain(Salon.Tomorrow, tuesday.Keys);
        Assert.Equal([salon.Ana], tuesday[Salon.Tomorrow.AddMinutes(30)]);
        Assert.Equal(new[] { salon.Ana, bogdan }.Order(), tuesday[Salon.Tomorrow.AddHours(5)].Order());
        Assert.Equal([bogdan], tuesday[Salon.Tomorrow.AddHours(6)]);
    }

    [Fact]
    public async Task Nobody_is_named_in_a_week_that_is_not_confirmed_which_has_times_only_for_a_default_service()
    {
        var client = Factory.CreateClient();
        var salon = await Salon.OpenAsync(client);
        var colouring = await client.AddServiceAsync(salon.Id, "Colouring");
        await client.PutAsJsonAsync($"{salon.Manage}/specialists/{salon.Ana}",
            new UpdateSpecialistRequest("Ana", [salon.Haircut, colouring], IsActive: true));

        var haircut = (await GetAsync(client, salon))[7];
        var other = await GetAsync(client, salon with { Haircut = colouring });

        Assert.False(haircut.IsConfirmed);
        Assert.NotEmpty(haircut.Times);
        Assert.All(haircut.Times, time => Assert.Empty(time.SpecialistIds));
        Assert.NotEmpty(other[0].Times);
        Assert.Empty(other[7].Times);
    }

    [Fact]
    public async Task Nobody_is_named_where_specialists_are_not_shown()
    {
        var client = Factory.CreateClient();
        var salon = await Salon.OpenAsync(client);
        await client.PutAsJsonAsync(salon.Manage, new UpdateOrganizationRequest("Salon Ana", IsActive: true, ShowsSpecialists: false));

        var today = (await GetAsync(client, salon))[0];

        Assert.True(today.IsConfirmed);
        Assert.NotEmpty(today.Times);
        Assert.All(today.Times, time => Assert.Empty(time.SpecialistIds));
    }

    [Fact]
    public async Task An_unknown_service_is_not_found()
    {
        var client = Factory.CreateClient();
        var salon = await Salon.OpenAsync(client);

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(Path(salon with { Haircut = Guid.NewGuid() }))).StatusCode);
    }

    private static string Path(Salon salon) => $"/organizations/{salon.Id}/free-days?serviceId={salon.Haircut}";

    private static async Task<FreeDayResponse[]> GetAsync(HttpClient client, Salon salon) =>
        (await client.GetFromJsonAsync<FreeDayResponse[]>(Path(salon)))!;
}
