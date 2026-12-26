using Csiusa.Booking.Application.Services;
using Csiusa.Booking.Application.WorkWeeks;
using Csiusa.Booking.Domain.Bookings;
using Csiusa.Booking.Domain.Organizations;
using Csiusa.Booking.Domain.Specialists;
using Csiusa.Time;
using ErrorOr;
using FluentValidation;
using Wolverine;
using Wolverine.Attributes;

namespace Csiusa.Booking.Application.Bookings;

// Books without choosing a Specialist (ADR-0012): in a WorkWeek that is not confirmed yet, and in a confirmed one only at an
// Organization that does not show its Specialists.
public sealed record RequestBooking(
    Guid OrganizationId,
    [property: Audit] Guid BookingId,
    Guid CustomerId,
    Guid ServiceId,
    DateTimeOffset StartsAt);

public sealed class RequestBookingValidator : AbstractValidator<RequestBooking>
{
    public RequestBookingValidator()
    {
        RuleFor(command => command.BookingId).NotEmpty();
        RuleFor(command => command.CustomerId).NotEmpty();
        RuleFor(command => command.ServiceId).NotEmpty();
        RuleFor(command => command.StartsAt).NotEmpty();
    }
}

public static class RequestBookingHandler
{
    public static async Task<(ErrorOr<Created> Result, OutgoingMessages Messages)> Handle(RequestBooking command,
        IOrganizationRepository organizations, WeekLoader weeks, ActiveServices activeServices, ISpecialistRepository specialists,
        IBookingRepository bookings, BookingAnnouncer announcer, IDateTimeProvider clock, CancellationToken cancellationToken)
    {
        using var activity = BookingTelemetry.StartRequesting(command.BookingId);

        var requested = await RequestAsync();
        if (requested.IsError)
        {
            BookingTelemetry.RecordRejected(activity, requested.Errors);
            return (requested.Errors, []);
        }

        var booking = requested.Value;
        bookings.Add(booking);
        if (booking.Status == BookingStatus.Confirmed)
        {
            BookingTelemetry.RecordConfirmed(activity);
            return (Result.Created, await announcer.ConfirmedAsync([booking], cancellationToken));
        }

        BookingTelemetry.RecordRequested(activity);

        var messages = await announcer.RequestedAsync(booking, cancellationToken);
        messages.Schedule(new DeclineUnansweredBooking(booking.OrganizationId, booking.Id), booking.StartsAt);
        return (Result.Created, messages);

        async Task<ErrorOr<Domain.Bookings.Booking>> RequestAsync()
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

            var everyone = await specialists.ListAsync(command.OrganizationId, cancellationToken);
            if (!week.WorkWeek.IsConfirmed)
            {
                return Domain.Bookings.Booking.Request(command.BookingId, command.CustomerId, service.Value, everyone,
                    command.StartsAt, week.Schedule, now);
            }

            return await organizations.FindAsync(command.OrganizationId, cancellationToken) is { Profile.ShowsSpecialists: false }
                ? Domain.Bookings.Booking.ConfirmWithAnyone(command.BookingId, command.CustomerId, service.Value, everyone,
                    command.StartsAt, week.Schedule, now)
                : BookingErrors.SpecialistRequired;
        }
    }
}
