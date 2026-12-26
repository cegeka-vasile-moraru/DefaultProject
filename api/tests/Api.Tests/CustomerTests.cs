using System.Net;
using System.Net.Http.Json;
using Csiusa.Booking.Infra.Contracts;
using Csiusa.Identity.Core.Customers;
using Csiusa.Identity.Infra.DAL;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Csiusa.Api.Tests;

// Who a Booking belongs to: the Customer behind the token, never one the request names (ADR-0011).
public sealed class CustomerTests(ApiFactory factory) : ApiTest(factory)
{
    [Fact]
    public async Task The_first_booking_creates_the_customer_and_later_ones_find_the_same()
    {
        var first = await BookAsync(ClientFor("auth0|ana"));
        var second = await BookAsync(ClientFor("auth0|ana"));

        Assert.Equal(first.CustomerId, second.CustomerId);
        Assert.Equal(1, await CountCustomersAsync());
    }

    // The other request has created the Customer but not committed yet, so ours finds none and tries to create it too.
    // Sending requests at the same moment is not enough: they seldom overlap here, and the test would prove nothing.
    [Fact]
    public async Task Two_first_bookings_at_once_create_one_customer()
    {
        using var scope = Factory.Services.CreateScope();
        var other = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        await using var transaction = await other.Database.BeginTransactionAsync();
        var customer = Customer.Create(Guid.NewGuid(), "auth0|ana");
        other.Customers.Add(customer);
        await other.SaveChangesAsync();

        var ours = BookAsync(ClientFor("auth0|ana"));
        await WaitUntilBlockedAsync(other);
        await transaction.CommitAsync();

        Assert.Equal(customer.Id, (await ours).CustomerId);
        Assert.Equal(1, await CountCustomersAsync());
    }

    [Fact]
    public async Task Another_customer_s_booking_is_not_found()
    {
        var booking = await BookAsync(ClientFor("auth0|ana"));
        var bogdan = ClientFor("auth0|bogdan");
        await BookAsync(bogdan);

        Assert.Equal(HttpStatusCode.NotFound, (await bogdan.GetAsync(PathOf(booking))).StatusCode);
    }

    [Fact]
    public async Task Someone_who_never_booked_finds_nothing_and_does_not_become_a_customer()
    {
        var booking = await BookAsync(ClientFor("auth0|ana"));

        Assert.Equal(HttpStatusCode.NotFound, (await ClientFor("auth0|bogdan").GetAsync(PathOf(booking))).StatusCode);
        Assert.Equal(1, await CountCustomersAsync());
    }

    [Fact]
    public async Task A_customer_id_in_the_request_is_ignored()
    {
        var ana = await BookAsync(ClientFor("auth0|ana"));
        var bogdan = ClientFor("auth0|bogdan");
        var salon = await Salon.OpenAsync(bogdan);
        var request = salon.NewBooking();

        var response = await bogdan.PostAsJsonAsync(salon.Bookings, new
        {
            request.BookingId,
            ana.CustomerId,
            request.SpecialistId,
            request.ServiceId,
            request.StartsAt,
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var stored = await bogdan.GetFromJsonAsync<BookingResponse>($"{salon.Bookings}/{request.BookingId}");
        Assert.NotEqual(ana.CustomerId, stored!.CustomerId);
    }

    private HttpClient ClientFor(string subject)
    {
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", TestTokens.Create(subject));
        return client;
    }

    private static string PathOf(BookingResponse booking) => $"/organizations/{booking.OrganizationId}/bookings/{booking.Id}";

    // Each at an Organization of its own, so the time is always free.
    private static async Task<BookingResponse> BookAsync(HttpClient client) => await (await Salon.OpenAsync(client)).BookAsync(client);

    // Until another connection waits for a lock this one holds.
    private static async Task WaitUntilBlockedAsync(IdentityDbContext holder)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        while (await holder.Database
            .SqlQuery<int>($"""SELECT count(*)::int AS "Value" FROM pg_stat_activity WHERE pg_backend_pid() = ANY(pg_blocking_pids(pid))""")
            .SingleAsync(timeout.Token) == 0)
        {
            await Task.Delay(20, timeout.Token);
        }
    }

    private async Task<int> CountCustomersAsync()
    {
        using var scope = Factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IdentityDbContext>().Customers.CountAsync();
    }
}
