using System.Net;
using System.Net.Http.Json;
using Csiusa.Booking.Infra.Contracts;

namespace Csiusa.Api.Tests;

// Sets up an Organization through the API, for the tests that are about what comes after it.
internal static class OrganizationSetup
{
    public static Task<Guid> CreateOrganizationAsync(this HttpClient client, string name = "Salon Ana") =>
        client.CreateAsync("/organizations", new CreateOrganizationRequest(name));

    public static Task<Guid> AddServiceAsync(this HttpClient client, Guid organizationId, string name = "Haircut",
        decimal price = 250, int durationMinutes = 30, bool isDefault = false) =>
        client.CreateAsync($"/organizations/{organizationId}/manage/services",
            new AddServiceRequest(name, price, durationMinutes, isDefault));

    public static Task<Guid> AddSpecialistAsync(this HttpClient client, Guid organizationId, string name, params Guid[] serviceIds) =>
        client.CreateAsync($"/organizations/{organizationId}/manage/specialists", new AddSpecialistRequest(name, serviceIds));

    public static async Task SetHoursAsync(this HttpClient client, Guid organizationId, string week, Guid specialistId,
        params HoursRange[] hours) =>
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsJsonAsync(
            $"/organizations/{organizationId}/manage/weeks/{week}/specialists/{specialistId}",
            new SetSpecialistHoursRequest(hours))).StatusCode);

    public static async Task ConfirmWeekAsync(this HttpClient client, Guid organizationId, string week) =>
        Assert.Equal(HttpStatusCode.NoContent,
            (await client.PostAsync($"/organizations/{organizationId}/manage/weeks/{week}/confirm", null)).StatusCode);

    // The id of what was created is the end of its address.
    private static async Task<Guid> CreateAsync<TRequest>(this HttpClient client, string path, TRequest request)
    {
        var response = await client.PostAsJsonAsync(path, request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return Guid.Parse(response.Headers.Location!.ToString().Split('/')[^1]);
    }
}
