using System.Net;
using System.Net.Http.Json;
using Csiusa.Booking.Infra.Contracts;
using Microsoft.AspNetCore.Http;

namespace Csiusa.Api.Tests;

public sealed class SpecialistTests(ApiFactory factory) : ApiTest(factory)
{
    [Fact]
    public async Task An_added_specialist_is_public_with_the_services_they_perform()
    {
        var client = Factory.CreateClient();
        var organization = await client.CreateOrganizationAsync();
        var haircut = await client.AddServiceAsync(organization);

        var ana = await client.AddSpecialistAsync(organization, "Ana", haircut, haircut);

        var specialist = Assert.Single(await ListAsync(client, $"{organization}"));
        Assert.Equal((ana, "Ana", true), (specialist.Id, specialist.Name, specialist.IsActive));
        Assert.Equal([haircut], specialist.ServiceIds);
    }

    [Fact]
    public async Task An_inactive_specialist_is_listed_only_for_who_manages_the_organization()
    {
        var client = Factory.CreateClient();
        var organization = await client.CreateOrganizationAsync();
        var ana = await client.AddSpecialistAsync(organization, "Ana");
        var haircut = await client.AddServiceAsync(organization);

        var updated = await client.PutAsJsonAsync($"/organizations/{organization}/manage/specialists/{ana}",
            new UpdateSpecialistRequest("Ana-Maria", [haircut], IsActive: false));

        Assert.Equal(HttpStatusCode.NoContent, updated.StatusCode);
        Assert.Empty(await ListAsync(client, $"{organization}"));
        var specialist = Assert.Single(await ListAsync(client, $"{organization}/manage"));
        Assert.Equal(("Ana-Maria", false), (specialist.Name, specialist.IsActive));
        Assert.Equal([haircut], specialist.ServiceIds);
    }

    [Fact]
    public async Task A_deleted_specialist_is_listed_nowhere_and_cannot_be_changed()
    {
        var client = Factory.CreateClient();
        var organization = await client.CreateOrganizationAsync();
        var path = $"/organizations/{organization}/manage/specialists/{await client.AddSpecialistAsync(organization, "Ana")}";

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync(path)).StatusCode);

        Assert.Empty(await ListAsync(client, $"{organization}/manage"));
        Assert.Equal(HttpStatusCode.NotFound,
            (await client.PutAsJsonAsync(path, new UpdateSpecialistRequest("Again", [], IsActive: true))).StatusCode);
    }

    [Fact]
    public async Task A_specialist_can_only_be_given_services_of_their_own_organization()
    {
        var client = Factory.CreateClient();
        var organization = await client.CreateOrganizationAsync();
        var elsewhere = await client.AddServiceAsync(await client.CreateOrganizationAsync("Garage"));
        var ana = await client.AddSpecialistAsync(organization, "Ana");

        var added = await client.PostAsJsonAsync($"/organizations/{organization}/manage/specialists",
            new AddSpecialistRequest("Bogdan", [elsewhere]));
        var updated = await client.PutAsJsonAsync($"/organizations/{organization}/manage/specialists/{ana}",
            new UpdateSpecialistRequest("Ana", [elsewhere], IsActive: true));

        await AssertUnknownServiceAsync(added);
        await AssertUnknownServiceAsync(updated);
    }

    [Fact]
    public async Task A_specialist_can_be_changed_after_one_of_their_services_was_deleted()
    {
        var client = Factory.CreateClient();
        var organization = await client.CreateOrganizationAsync();
        var haircut = await client.AddServiceAsync(organization);
        var ana = await client.AddSpecialistAsync(organization, "Ana", haircut);
        await client.DeleteAsync($"/organizations/{organization}/manage/services/{haircut}");

        var updated = await client.PutAsJsonAsync($"/organizations/{organization}/manage/specialists/{ana}",
            new UpdateSpecialistRequest("Ana-Maria", [haircut], IsActive: true));

        Assert.Equal(HttpStatusCode.NoContent, updated.StatusCode);
    }

    [Fact]
    public async Task A_specialist_without_a_name_or_a_list_of_services_is_refused_by_field()
    {
        var client = Factory.CreateClient();
        var organization = await client.CreateOrganizationAsync();

        var response = await client.PostAsJsonAsync($"/organizations/{organization}/manage/specialists", new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        Assert.Equal(["name", "serviceIds"], problem!.Errors.Keys.Order(StringComparer.Ordinal));
    }

    private static async Task AssertUnknownServiceAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Specialist.UnknownService",
            (await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>())!.Errors.Keys);
    }

    private static async Task<SpecialistResponse[]> ListAsync(HttpClient client, string organization) =>
        (await client.GetFromJsonAsync<SpecialistResponse[]>($"/organizations/{organization}/specialists"))!;
}
