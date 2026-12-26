using System.Net.Http.Json;
using Csiusa.Booking.Application.Bookings;
using Csiusa.Booking.Infra.Contracts;
using Csiusa.IntegrationEvents.Booking;
using Wolverine;
using Wolverine.Tracking;

namespace Csiusa.Api.Tests;

// Which change to a Booking publishes which integration event, one per Booking.
public sealed class BookingAnnouncementTests(ApiFactory factory) : ApiTest(factory)
{
    [Fact]
    public async Task A_request_is_announced_when_it_is_made_and_again_when_its_week_is_confirmed()
    {
        var client = Factory.CreateClient();
        var salon = await Salon.OpenAsync(client, isWeekConfirmed: false);
        var first = salon.NewRequest();
        var second = first with { BookingId = Guid.NewGuid(), StartsAt = Salon.Tomorrow.AddHours(1) };

        var requested = await TrackAsync(async () =>
        {
            await salon.BookAsync(client, first);
            await salon.BookAsync(client, second);
        });
        var confirmed = await TrackAsync(() => client.ConfirmWeekAsync(salon.Id, Salon.Week));

        Assert.Equal([first.BookingId, second.BookingId],
            requested.Executed.MessagesOf<BookingRequested>().OrderBy(message => message.StartsAt).Select(message => message.BookingId));
        Assert.Empty(requested.Executed.MessagesOf<BookingConfirmed>());
        var events = confirmed.Executed.MessagesOf<BookingConfirmed>().OrderBy(message => message.StartsAt).ToList();
        Assert.Equal([first.BookingId, second.BookingId], events.Select(message => message.BookingId));
        Assert.Equal(("Salon Ana", "Haircut", "Ana", TimeSpan.FromHours(2)),
            (events[0].OrganizationName, events[0].ServiceName, events[0].SpecialistName, events[0].StartsAt.Offset));
        Assert.Equal(4, Factory.Emails.Sent.Count);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_declined_request_is_announced_also_when_nobody_answered_it(bool isAnswered)
    {
        var client = Factory.CreateClient();
        var salon = await Salon.OpenAsync(client, isWeekConfirmed: false);
        var request = await salon.BookAsync(client, salon.NewRequest());

        var session = isAnswered
            ? await TrackAsync(() => client.PostAsync($"{salon.Manage}/bookings/{request.Id}/decline", null))
            : await Factory.Services.TrackActivity().Timeout(TimeSpan.FromSeconds(30))
                .InvokeMessageAndWaitAsync(new DeclineUnansweredBooking(salon.Id, request.Id));

        Assert.Equal(request.Id, session.Executed.SingleMessage<BookingDeclined>().BookingId);
    }

    [Fact]
    public async Task A_booking_that_moves_announces_its_new_specialist_and_nothing_when_it_stays()
    {
        var client = Factory.CreateClient();
        var salon = await Salon.OpenAsync(client);
        var bogdan = await client.AddSpecialistAsync(salon.Id, "Bogdan", salon.Haircut);
        await client.SetHoursAsync(salon.Id, Salon.Week, bogdan, Salon.WorkingDays(9, 17));
        var booking = await salon.BookAsync(client);

        var moved = await TrackAsync(() => AssignAsync(bogdan));
        var stayed = await TrackAsync(() => AssignAsync(bogdan));

        Assert.Equal((booking.Id, "Bogdan"), (moved.Executed.SingleMessage<BookingSpecialistChanged>().BookingId,
            moved.Executed.SingleMessage<BookingSpecialistChanged>().SpecialistName));
        Assert.Empty(moved.Executed.MessagesOf<BookingConfirmed>());
        Assert.Empty(stayed.Executed.MessagesOf<BookingSpecialistChanged>());

        async Task AssignAsync(Guid specialist) => (await client.PostAsJsonAsync($"{salon.Manage}/bookings/{booking.Id}/assign",
            new AssignSpecialistRequest(specialist))).EnsureSuccessStatusCode();
    }

    [Theory]
    [InlineData("")]
    [InlineData("/specialists/{ana}")]
    public async Task Every_booking_cancelled_by_a_deletion_is_announced_and_none_by_one_that_was_refused(string deleted)
    {
        var client = Factory.CreateClient();
        var salon = await Salon.OpenAsync(client);
        var first = await salon.BookAsync(client);
        var second = await salon.BookAsync(client, salon.NewBooking() with { StartsAt = Salon.Tomorrow.AddHours(1) });
        // Deleted earlier, but the Bookings still name it.
        await client.DeleteAsync($"{salon.Manage}/services/{salon.Haircut}");
        var path = salon.Manage + deleted.Replace("{ana}", salon.Ana.ToString(), StringComparison.Ordinal);

        var refused = await TrackAsync(() => client.DeleteAsync(path));
        var cancelled = await TrackAsync(() => client.DeleteAsync($"{path}?cancelBookings=true"));

        Assert.Empty(refused.Executed.MessagesOf<BookingCancelled>());
        var events = cancelled.Executed.MessagesOf<BookingCancelled>().OrderBy(message => message.StartsAt).ToList();
        Assert.Equal([first.Id, second.Id], events.Select(message => message.BookingId));
        Assert.All(events, message => Assert.Equal("Haircut", message.ServiceName));
    }

    [Fact]
    public async Task A_booking_the_customer_cancels_is_announced()
    {
        var client = Factory.CreateClient();
        var salon = await Salon.OpenAsync(client);
        var booking = await salon.BookAsync(client);

        var session = await TrackAsync(() => client.PostAsync($"{salon.Bookings}/{booking.Id}/cancel", null));

        Assert.Equal(booking.Id, session.Executed.SingleMessage<BookingCancelled>().BookingId);
    }

    private Task<ITrackedSession> TrackAsync(Func<Task> action) => Factory.Services.TrackActivity()
        .Timeout(TimeSpan.FromSeconds(30))
        .ExecuteAndWaitAsync((Func<IMessageContext, Task>)(async _ => await action()));
}
