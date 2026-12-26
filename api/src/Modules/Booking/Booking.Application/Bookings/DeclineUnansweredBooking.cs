using Csiusa.Booking.Application.WorkWeeks;
using Csiusa.Booking.Domain.Bookings;
using Wolverine;
using Wolverine.Attributes;
using Wolverine.ErrorHandling;
using Wolverine.Runtime.Handlers;

namespace Csiusa.Booking.Application.Bookings;

// Scheduled when a Booking is requested, for the moment it starts. It waits in the database for up to 8 weeks under
// this identity, so moving or renaming the type does not strand it.
[MessageIdentity("booking.decline-unanswered")]
public sealed record DeclineUnansweredBooking(Guid OrganizationId, [property: Audit] Guid BookingId);

public static class DeclineUnansweredBookingHandler
{
    public static void Configure(HandlerChain chain) =>
        chain.OnAnyException()
            .RetryWithCooldown(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(30))
            .Then.MoveToErrorQueue();

    public static async Task<OutgoingMessages> Handle(DeclineUnansweredBooking command, WeekLoader weeks,
        BookingAnnouncer announcer, CancellationToken cancellationToken)
    {
        // Most were answered long ago.
        if (await weeks.LockWithBookingAsync(command.OrganizationId, command.BookingId, cancellationToken)
            is not var (_, booking) || booking.Status != BookingStatus.Requested)
        {
            return [];
        }

        booking.Decline();
        return await announcer.DeclinedAsync(booking, cancellationToken);
    }
}
