using Csiusa.Booking.Application.Bookings;
using Csiusa.Booking.Domain.Bookings;
using Csiusa.IntegrationEvents.Booking;
using ErrorOr;
using Microsoft.Extensions.DependencyInjection;
using Wolverine.Tracking;

namespace Csiusa.Api.Tests.Handlers;

// ConfirmBooking through Wolverine, below HTTP: the handler with its real middleware (validation, transaction,
// Outbox) against Postgres, invoked the way its endpoint invokes it.
public sealed class ConfirmBookingTests(ApiFactory factory) : ApiTest(factory)
{
    [Fact]
    public async Task A_valid_booking_is_stored_and_its_BookingConfirmed_handled_after_commit()
    {
        var command = NewCommand();

        var (session, result) = await Factory.Services.TrackActivity()
            .Timeout(TimeSpan.FromSeconds(30))
            .InvokeAndWaitAsync<ErrorOr<Created>>(command);

        Assert.False(result.IsError);
        Assert.True(await IsStoredAsync(command));
        Assert.Equal(command.BookingId, session.Executed.SingleMessage<BookingConfirmed>().BookingId);
        Assert.Single(Factory.Emails.Sent);
    }

    // The handler reads the time from IDateTimeProvider, which the tests control: once the clock passes the
    // start, the same command breaks a business rule, and nothing is stored or published.
    [Fact]
    public async Task A_booking_the_clock_has_passed_is_rejected_stores_nothing_and_publishes_nothing()
    {
        var command = NewCommand();
        Factory.Clock.Advance(TimeSpan.FromDays(2));

        var (session, result) = await Factory.Services.TrackActivity()
            .Timeout(TimeSpan.FromSeconds(30))
            .InvokeAndWaitAsync<ErrorOr<Created>>(command);

        Assert.Equal([BookingErrors.StartsInThePast.Code], result.Errors.Select(error => error.Code));
        Assert.False(await IsStoredAsync(command));
        Assert.Empty(session.Sent.AllMessages());
        Assert.Empty(session.NoRoutes.AllMessages());
        Assert.Empty(Factory.Emails.Sent);
    }

    private static ConfirmBooking NewCommand()
    {
        var startsAt = ApiFactory.Now.AddDays(1);
        return new ConfirmBooking(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(),
            startsAt, startsAt.AddMinutes(30));
    }

    private async Task<bool> IsStoredAsync(ConfirmBooking command)
    {
        using var scope = Factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IBookingRepository>()
            .FindAsync(command.BookingId, command.CustomerId, CancellationToken.None) is not null;
    }
}
