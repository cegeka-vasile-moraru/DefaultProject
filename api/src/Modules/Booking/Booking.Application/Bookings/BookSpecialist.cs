using Csiusa.Booking.Application.Services;
using Csiusa.Booking.Application.WorkWeeks;
using Csiusa.Booking.Domain.Bookings;
using Csiusa.Booking.Domain.Organizations;
using Csiusa.Booking.Domain.Specialists;
using Csiusa.Booking.Domain.WorkWeeks;
using Csiusa.Time;
using ErrorOr;
using FluentValidation;
using Wolverine;
using Wolverine.Attributes;

namespace Csiusa.Booking.Application.Bookings;

// Books in a confirmed WorkWeek, where the Customer chooses the Specialist.
// [Audit]: Wolverine adds the booking id to its log lines and its span for this command.
public sealed record BookSpecialist(
    Guid OrganizationId,
    [property: Audit] Guid BookingId,
    Guid CustomerId,
    Guid ServiceId,
    Guid SpecialistId,
    DateTimeOffset StartsAt);

// Checks a BookSpecialist's input before its handler runs. Business rules (when it may start, who is free) stay in
// the domain.
public sealed class BookSpecialistValidator : AbstractValidator<BookSpecialist>
{
    public BookSpecialistValidator()
    {
        RuleFor(command => command.BookingId).NotEmpty();
        RuleFor(command => command.CustomerId).NotEmpty();
        RuleFor(command => command.ServiceId).NotEmpty();
        RuleFor(command => command.SpecialistId).NotEmpty();
        RuleFor(command => command.StartsAt).NotEmpty();
    }
}

public static class BookSpecialistHandler
{
    // One use case, one transaction: Wolverine sees the DbContext behind the repositories and calls SaveChanges when
    // this returns. The returned integration events are written to the Outbox in that same transaction, so they go
    // out if and only if the Booking is stored.
    //
    // The caller asks for the ErrorOr<Created> through IMessageBus.InvokeAsync<ErrorOr<Created>>, so Wolverine hands
    // it back instead of publishing it. On an expected failure nothing is added and there are no
    // messages: SaveChanges still runs, but has nothing to write.
    public static async Task<(ErrorOr<Created> Result, OutgoingMessages Messages)> Handle(BookSpecialist command,
        WeekLoader weeks, ActiveServices activeServices, ISpecialistRepository specialists, IBookingRepository bookings,
        BookingAnnouncer announcer, IDateTimeProvider clock, CancellationToken cancellationToken)
    {
        using var activity = BookingTelemetry.StartConfirming(command.BookingId);

        var confirmed = await ConfirmAsync();
        if (confirmed.IsError)
        {
            BookingTelemetry.RecordRejected(activity, confirmed.Errors);
            return (confirmed.Errors, []);
        }

        var booking = confirmed.Value;
        bookings.Add(booking);
        BookingTelemetry.RecordConfirmed(activity);

        return (Result.Created, await announcer.ConfirmedAsync([booking], cancellationToken));

        async Task<ErrorOr<Domain.Bookings.Booking>> ConfirmAsync()
        {
            var now = new DateTimeOffset(clock.UtcNow);

            // Before the lock, which would start a week for any date that is sent.
            var start = Domain.Bookings.Booking.CheckStart(command.StartsAt, now);
            if (start.IsError)
            {
                return start.Errors;
            }

            if (await weeks.LockAsync(command.OrganizationId, command.StartsAt, cancellationToken) is not { } week)
            {
                return OrganizationErrors.NotFound;
            }

            var service = await activeServices.FindAsync(command.OrganizationId, command.ServiceId, cancellationToken);
            if (service.IsError)
            {
                return service.Errors;
            }

            if (await specialists.FindAsync(command.OrganizationId, command.SpecialistId, cancellationToken)
                is not { IsActive: true } specialist)
            {
                return SpecialistErrors.NotFound;
            }

            if (!week.WorkWeek.IsConfirmed)
            {
                return WorkWeekErrors.NotConfirmed;
            }

            return Domain.Bookings.Booking.Confirm(command.BookingId, command.CustomerId, service.Value, specialist,
                command.StartsAt, week.Schedule, now);
        }
    }
}
