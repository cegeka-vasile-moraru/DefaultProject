using System.Net;
using System.Net.Http.Json;
using Csiusa.Booking.Infra.Contracts;
using Microsoft.AspNetCore.Http;

namespace Csiusa.Api.Tests;

public sealed class OrganizationTests(ApiFactory factory) : ApiTest(factory)
{
    private static readonly CreateOrganizationRequest Salon = new("Salon Ana", "https://ana.example/logo.svg", "#AA3355", "#ffffff",
        "Str. Pușkin 1, Chișinău", "+373 22 000 000", "salon@ana.example", "https://ana.example", ShowsServices: false);

    [Fact]
    public async Task A_created_organization_is_public_with_its_whole_profile()
    {
        var id = await CreateAsync(Salon);
        var visitor = Visitor();

        var organization = await visitor.GetFromJsonAsync<OrganizationResponse>($"/organizations/{id}");

        Assert.Equal(new OrganizationResponse(id, Salon.Name, Salon.LogoLink, Salon.PrimaryColor, Salon.AccentColor,
            Salon.Address, Salon.Phone, Salon.Email, Salon.Website, ShowsServices: false, ShowsSpecialists: true,
            IsActive: true), organization);
        Assert.Equal([organization!], await ListAsync(visitor));
    }

    [Fact]
    public async Task Only_a_name_is_required()
    {
        var id = await CreateAsync(new CreateOrganizationRequest("Garage"));

        Assert.Null((await Visitor().GetFromJsonAsync<OrganizationResponse>($"/organizations/{id}"))!.LogoLink);
    }

    [Fact]
    public async Task An_inactive_organization_leaves_the_list_and_can_be_switched_back_on()
    {
        var client = Factory.CreateClient();
        var id = await CreateAsync(Salon);

        await UpdateAsync(id, new UpdateOrganizationRequest("Salon Ana-Maria", IsActive: false));

        Assert.Empty(await ListAsync(client));
        var inactive = await client.GetFromJsonAsync<OrganizationResponse>($"/organizations/{id}");
        Assert.Equal(("Salon Ana-Maria", null, false), (inactive!.Name, inactive.LogoLink, inactive.IsActive));

        await UpdateAsync(id, new UpdateOrganizationRequest("Salon Ana-Maria", IsActive: true));

        Assert.Single(await ListAsync(client));
    }

    [Fact]
    public async Task A_deleted_organization_is_gone_everywhere()
    {
        var client = Factory.CreateClient();
        var id = await CreateAsync(Salon);

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/organizations/{id}/manage")).StatusCode);

        Assert.Empty(await ListAsync(client));
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/organizations/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync($"/organizations/{id}/manage")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PutAsJsonAsync($"/organizations/{id}/manage",
            new UpdateOrganizationRequest("Back again", IsActive: true))).StatusCode);
    }

    // The booking page links to these addresses, so a script in one would run there.
    [Fact]
    public async Task A_profile_with_wrong_values_is_refused_by_field()
    {
        var response = await Factory.CreateClient().PostAsJsonAsync("/organizations", new CreateOrganizationRequest(
            "", "javascript:alert(1)", "red", "#12345", Email: "no address", Website: "ana.example"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        Assert.Equal(["accentColor", "email", "logoLink", "name", "primaryColor", "website"],
            problem!.Errors.Keys.Order(StringComparer.Ordinal));
        Assert.Empty(await ListAsync(Visitor()));
    }

    private HttpClient Visitor()
    {
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = null;
        return client;
    }

    private async Task<Guid> CreateAsync(CreateOrganizationRequest request)
    {
        var response = await Factory.CreateClient().PostAsJsonAsync("/organizations", request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return Guid.Parse(response.Headers.Location!.ToString().Split('/')[^1]);
    }

    private async Task UpdateAsync(Guid id, UpdateOrganizationRequest request) =>
        Assert.Equal(HttpStatusCode.NoContent,
            (await Factory.CreateClient().PutAsJsonAsync($"/organizations/{id}/manage", request)).StatusCode);

    private static async Task<OrganizationResponse[]> ListAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<OrganizationResponse[]>("/organizations"))!;
}
