using FluentValidation;

namespace Csiusa.Booking.Core.Application;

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
