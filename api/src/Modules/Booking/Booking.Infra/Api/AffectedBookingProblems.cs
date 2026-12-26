using Csiusa.Booking.Application.Bookings;
using Csiusa.Booking.Domain.Bookings;
using Csiusa.Http;
using ErrorOr;
using Microsoft.AspNetCore.Http;

namespace Csiusa.Booking.Infra.Api;

internal static class AffectedBookingProblems
{
    // For a change that may cancel Bookings: its 409 lists them under "bookings", as any other response shows a Booking.
    public static IResult ToProblemWithBookings(this List<Error> errors) => errors
        .ConvertAll(error => error.Metadata?.GetValueOrDefault(BookingErrors.BookingsKey) is IReadOnlyList<BookingDetails> bookings
            ? BookingErrors.WouldBeCancelled(bookings.Select(booking => booking.ToResponse()).ToList())
            : error)
        .ToProblem();
}
