using Csiusa.Booking.Domain.Bookings;
using Csiusa.IntegrationEvents.Booking;
using Csiusa.Time;
using ErrorOr;
using FluentValidation;
using Wolverine.Attributes;

namespace Csiusa.Booking.Application.Bookings;

// [Audit]: Wolverine adds the booking id to its log lines and its span for this command.
public sealed record ConfirmBooking(
    [property: Audit] Guid BookingId,
    Guid CustomerId,
    Guid SpecialistId,
    Guid ServiceId,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt);

// Checks a ConfirmBooking's input before its handler runs: every id given, both times set.
// Business rules (a TimeSlot ends after it starts, at most 8 hours, not in the past) stay in the domain.
public sealed class ConfirmBookingValidator : AbstractValidator<ConfirmBooking>
{
    public ConfirmBookingValidator()
    {
        RuleFor(command => command.BookingId).NotEmpty();
        RuleFor(command => command.CustomerId).NotEmpty();
        RuleFor(command => command.SpecialistId).NotEmpty();
        RuleFor(command => command.ServiceId).NotEmpty();
        RuleFor(command => command.StartsAt).NotEmpty();
        RuleFor(command => command.EndsAt).NotEmpty();
    }
}

public static class ConfirmBookingHandler
{
    // One use case, one transaction: Wolverine sees the DbContext behind IBookingRepository and
    // calls SaveChanges when this returns. The returned integration event is written to the Outbox
    // in that same transaction, so it goes out if and only if the Booking is stored.
    //
    // The caller asks for the ErrorOr<Created> through IMessageBus.InvokeAsync<ErrorOr<Created>>, so
    // Wolverine hands it back instead of publishing it. On an expected failure nothing is added and the
    // event is null, which Wolverine does not cascade: SaveChanges still runs, but has nothing to write.
    public static (ErrorOr<Created> Result, BookingConfirmed? Event) Handle(ConfirmBooking command,
        IBookingRepository bookings, IDateTimeProvider clock)
    {
        using var activity = BookingTelemetry.StartConfirming(command);

        var confirmed = Domain.Bookings.Booking.Confirm(command.BookingId, command.CustomerId,
            command.SpecialistId, command.ServiceId, command.StartsAt, command.EndsAt, new DateTimeOffset(clock.UtcNow));

        if (confirmed.IsError)
        {
            BookingTelemetry.RecordRejected(activity, confirmed.Errors);
            return (confirmed.Errors, null);
        }

        var booking = confirmed.Value;
        bookings.Add(booking);
        BookingTelemetry.RecordConfirmed(activity);

        return (Result.Created, new BookingConfirmed(booking.Id, booking.CustomerId, booking.SpecialistId,
            booking.ServiceId, booking.StartsAt, booking.EndsAt));
    }
}
