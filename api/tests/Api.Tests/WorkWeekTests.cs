using System.Net;
using System.Net.Http.Json;
using Csiusa.Booking.Infra.Contracts;

namespace Csiusa.Api.Tests;

// ApiFactory.Now is the Monday of 2030-W02.
public sealed class WorkWeekTests(ApiFactory factory) : ApiTest(factory)
{
    private static readonly DateOnly Monday = new(2030, 1, 7);
    private static readonly HoursRange MondayMorning = new(Monday, new TimeOnly(9, 0), new TimeOnly(13, 0));

    [Fact]
    public async Task A_confirmed_week_is_what_the_next_one_proposes()
    {
        var client = Factory.CreateClient();
        var organization = await client.CreateOrganizationAsync();
        var ana = await client.AddSpecialistAsync(organization, "Ana");
        var bogdan = await client.AddSpecialistAsync(organization, "Bogdan");

        await client.SetHoursAsync(organization, "2030-W02", ana, MondayMorning);
        await client.ConfirmWeekAsync(organization, "2030-W02");

        var confirmed = await GetAsync(client, organization, "2030-W02");
        Assert.Equal(("2030-W02", Monday, true), (confirmed.Week, confirmed.Monday, confirmed.IsConfirmed));
        Assert.Equal([MondayMorning], HoursOf(confirmed, ana));
        Assert.Empty(HoursOf(confirmed, bogdan));

        var next = await GetAsync(client, organization, "2030-W03");
        Assert.False(next.IsConfirmed);
        Assert.Equal([MondayMorning with { Date = Monday.AddDays(7) }], HoursOf(next, ana));
    }

    [Fact]
    public async Task Hours_added_to_a_confirmed_week_count_but_are_not_proposed_again()
    {
        var client = Factory.CreateClient();
        var organization = await client.CreateOrganizationAsync();
        var ana = await client.AddSpecialistAsync(organization, "Ana");
        await client.SetHoursAsync(organization, "2030-W02", ana, MondayMorning);
        await client.ConfirmWeekAsync(organization, "2030-W02");
        var extraSaturday = MondayMorning with { Date = Monday.AddDays(5) };

        await client.SetHoursAsync(organization, "2030-W02", ana, MondayMorning, extraSaturday);

        Assert.Equal([MondayMorning, extraSaturday], HoursOf(await GetAsync(client, organization, "2030-W02"), ana));
        Assert.Single(HoursOf(await GetAsync(client, organization, "2030-W03"), ana));
    }

    [Fact]
    public async Task Confirming_twice_or_a_week_that_is_over_is_a_conflict()
    {
        var client = Factory.CreateClient();
        var organization = await client.CreateOrganizationAsync();
        await client.ConfirmWeekAsync(organization, "2030-W02");

        var twice = await client.PostAsync(Confirm(organization, "2030-W02"), null);
        var over = await client.PostAsync(Confirm(organization, "2030-W01"), null);

        await twice.AssertConflictAsync("WorkWeek.AlreadyConfirmed");
        await over.AssertConflictAsync("WorkWeek.Over");
    }

    [Fact]
    public async Task Of_two_people_confirming_the_same_week_at_once_one_gets_a_conflict()
    {
        var client = Factory.CreateClient();
        var organization = await client.CreateOrganizationAsync();

        var responses = await Task.WhenAll(
            Enumerable.Range(0, 5).Select(_ => client.PostAsync(Confirm(organization, "2030-W02"), null)));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.NoContent);
        Assert.Equal(4, responses.Count(response => response.StatusCode == HttpStatusCode.Conflict));
    }

    [Fact]
    public async Task A_week_of_an_unknown_organization_or_specialist_is_not_found()
    {
        var client = Factory.CreateClient();
        var organization = await client.CreateOrganizationAsync();
        var elsewhere = await client.AddSpecialistAsync(await client.CreateOrganizationAsync("Garage"), "Bogdan");
        var unknown = Guid.NewGuid();
        var hours = new SetSpecialistHoursRequest([MondayMorning]);

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/organizations/{unknown}/manage/weeks/2030-W02")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsync(Confirm(unknown, "2030-W02"), null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await client.PutAsJsonAsync($"/organizations/{organization}/manage/weeks/2030-W02/specialists/{elsewhere}", hours)).StatusCode);
    }

    [Theory]
    [InlineData("1")]
    [InlineData("2030-W54")]
    public async Task Something_that_is_not_a_week_is_a_bad_request(string week)
    {
        var client = Factory.CreateClient();
        var organization = await client.CreateOrganizationAsync();

        var response = await client.GetAsync($"/organizations/{organization}/manage/weeks/{week}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static string Confirm(Guid organization, string week) => $"/organizations/{organization}/manage/weeks/{week}/confirm";

    private static IReadOnlyList<HoursRange> HoursOf(WorkWeekResponse week, Guid specialist) =>
        week.Specialists.Single(entry => entry.SpecialistId == specialist).Hours;

    private static async Task<WorkWeekResponse> GetAsync(HttpClient client, Guid organization, string week) =>
        (await client.GetFromJsonAsync<WorkWeekResponse>($"/organizations/{organization}/manage/weeks/{week}"))!;
}
