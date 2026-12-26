using Csiusa.IntegrationEvents.Booking;

namespace Csiusa.Booking.Application.Bookings;

internal static class BookingMessages
{
    public static BookingConfirmed ToConfirmed(this Domain.Bookings.Booking booking) =>
        new(booking.Id, booking.CustomerId, booking.SpecialistId.GetValueOrDefault(), booking.ServiceId, booking.StartsAt, booking.EndsAt);
}
