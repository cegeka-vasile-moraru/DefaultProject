using DefaultProject.Modules.Booking.Contracts;
using Microsoft.Extensions.Logging;

namespace DefaultProject.Modules.Booking.Application;

// Stand-in for a Notification: proves the cascaded event travels through a durable local
// queue. Real delivery (email) and its owning module are not decided yet.
public static partial class SendBookingConfirmationHandler
{
    public static void Handle(BookingConfirmed @event, ILogger<BookingConfirmed> logger) =>
        LogNotificationPlaceholder(logger, @event.BookingId, @event.CustomerId);

    [LoggerMessage(Level = LogLevel.Information,
        Message = "Notification for Booking {BookingId} to Customer {CustomerId} would be sent here")]
    private static partial void LogNotificationPlaceholder(ILogger logger, Guid bookingId, Guid customerId);
}
