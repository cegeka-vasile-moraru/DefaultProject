using System.Net;
using System.Net.Http.Json;
using Csiusa.Booking.Infra.Contracts;
using Microsoft.AspNetCore.Http;

namespace Csiusa.Api.Tests;

public sealed class ServiceTests(ApiFactory factory) : ApiTest(factory)
{
    [Fact]
    public async Task An_added_service_is_public_with_its_price_in_the_local_currency()
    {
        var client = Factory.CreateClient();
        var organization = await client.CreateOrganizationAsync();

        var id = await client.AddServiceAsync(organization, "Haircut", 249.50m, 45, isDefault: true);

        Assert.Equal([new ServiceResponse(id, "Haircut", 249.50m, "MDL", 45, IsDefault: true, IsActive: true)],
            await ListAsync(client, organization));
    }

    [Fact]
    public async Task An_inactive_service_is_listed_only_for_who_manages_it()
    {
        var client = Factory.CreateClient();
        var organization = await client.CreateOrganizationAsync();
        var id = await client.AddServiceAsync(organization, isDefault: true);

        var updated = await client.PutAsJsonAsync($"/organizations/{organization}/manage/services/{id}",
            new UpdateServiceRequest("Haircut, old price", IsDefault: false, IsActive: false));

        Assert.Equal(HttpStatusCode.NoContent, updated.StatusCode);
        Assert.Empty(await ListAsync(client, organization));
        var service = Assert.Single(await ListAsync(client, $"{organization}/manage"));
        Assert.Equal(("Haircut, old price", 250m, 30, false, false),
            (service.Name, service.Price, service.DurationMinutes, service.IsDefault, service.IsActive));
    }

    [Fact]
    public async Task A_deleted_service_is_listed_nowhere_and_cannot_be_changed()
    {
        var client = Factory.CreateClient();
        var organization = await client.CreateOrganizationAsync();
        var path = $"/organizations/{organization}/manage/services/{await client.AddServiceAsync(organization)}";

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync(path)).StatusCode);

        Assert.Empty(await ListAsync(client, $"{organization}/manage"));
        Assert.Equal(HttpStatusCode.NotFound, (await client.PutAsJsonAsync(path, new UpdateServiceRequest("Again", true, true))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync(path)).StatusCode);
    }

    [Fact]
    public async Task A_service_is_reached_only_through_its_own_organization()
    {
        var client = Factory.CreateClient();
        var id = await client.AddServiceAsync(await client.CreateOrganizationAsync());
        var other = await client.CreateOrganizationAsync("Garage");

        Assert.Empty(await ListAsync(client, other));
        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync($"/organizations/{other}/manage/services/{id}")).StatusCode);
    }

    [Fact]
    public async Task The_services_of_a_deleted_or_unknown_organization_are_not_found()
    {
        var client = Factory.CreateClient();
        var deleted = await client.CreateOrganizationAsync();
        var id = await client.AddServiceAsync(deleted);
        await client.DeleteAsync($"/organizations/{deleted}/manage");

        Assert.All([deleted, Guid.NewGuid()], organization =>
        {
            Assert.Equal(HttpStatusCode.NotFound, client.GetAsync($"/organizations/{organization}/services").Result.StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, client.PostAsJsonAsync($"/organizations/{organization}/manage/services",
                new AddServiceRequest("Haircut", 1, 1)).Result.StatusCode);
        });
        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync($"/organizations/{deleted}/manage/services/{id}")).StatusCode);
    }

    [Fact]
    public async Task A_service_with_wrong_values_is_refused_by_field()
    {
        var client = Factory.CreateClient();
        var organization = await client.CreateOrganizationAsync();

        var response = await client.PostAsJsonAsync($"/organizations/{organization}/manage/services",
            new AddServiceRequest(" ", -0.001m, 0));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        Assert.Equal(["durationMinutes", "name", "price"], problem!.Errors.Keys.Order(StringComparer.Ordinal));
    }

    private static Task<ServiceResponse[]> ListAsync(HttpClient client, Guid organization) => ListAsync(client, $"{organization}");

    private static async Task<ServiceResponse[]> ListAsync(HttpClient client, string organization) =>
        (await client.GetFromJsonAsync<ServiceResponse[]>($"/organizations/{organization}/services"))!;
}
