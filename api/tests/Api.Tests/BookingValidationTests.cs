using System.Net;
using System.Net.Http.Json;
using Csiusa.Booking.Infra.Contracts;
using Microsoft.AspNetCore.Http;
using Wolverine;
using Wolverine.Tracking;

namespace Csiusa.Api.Tests;

public sealed class BookingValidationTests(ApiFactory factory) : ApiTest(factory)
{
    // The domain's rules: each failure is keyed by its error code, and every broken one is listed.
    [Fact]
    public async Task A_booking_breaking_several_rules_lists_them_all_and_publishes_nothing()
    {
        var salon = await Salon.OpenAsync(Factory.CreateClient());

        await AssertRefusedAsync(salon, salon.NewBooking() with { StartsAt = ApiFactory.Now.AddMinutes(-20) },
            "Booking.StartsBetweenSteps", "Booking.StartsInThePast");
    }

    // BookSpecialistValidator runs before the handler; each failure is keyed by the JSON field it is about.
    [Fact]
    public async Task A_booking_missing_its_specialist_and_service_fails_its_validator_and_publishes_nothing()
    {
        var salon = await Salon.OpenAsync(Factory.CreateClient());

        await AssertRefusedAsync(salon, new BookRequest(Guid.NewGuid(), Guid.Empty, Guid.Empty, Salon.Tomorrow),
            "serviceId", "specialistId");
    }

    private async Task AssertRefusedAsync(Salon salon, BookRequest request, params string[] keys)
    {
        var client = Factory.CreateClient();

        HttpResponseMessage? response = null;
        var session = await Factory.Services.TrackActivity()
            .Timeout(TimeSpan.FromSeconds(30))
            .ExecuteAndWaitAsync((Func<IMessageContext, Task>)(async _ =>
                response = await client.PostAsJsonAsync(salon.Bookings, request)));

        Assert.Equal(HttpStatusCode.BadRequest, response!.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>();
        Assert.Equal(keys, problem!.Errors.Keys.Order(StringComparer.Ordinal));
        Assert.Equal(salon.Bookings, problem.Instance);

        // Neither the integration event nor the handler's ErrorOr result may leave the handler as a message.
        Assert.Empty(session.Sent.AllMessages());
        Assert.Empty(session.NoRoutes.AllMessages());

        var stored = await client.GetAsync($"{salon.Bookings}/{request.BookingId}");
        Assert.Equal(HttpStatusCode.NotFound, stored.StatusCode);
    }
}
