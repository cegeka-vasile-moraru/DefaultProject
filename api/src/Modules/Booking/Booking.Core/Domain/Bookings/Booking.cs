using Csiusa.Booking.Core.Domain.Bookings.Rules;
using Csiusa.DomainModel;
using ErrorOr;

namespace Csiusa.Booking.Core.Domain.Bookings;

// Placeholder shape: the real aggregate boundary is still open
// ("Decide Booking aggregate boundaries"). Keep it thin until that lands.
public sealed class Booking : AggregateRoot
{
    private Booking() { }

    public Guid CustomerId { get; private set; }
    public Guid SpecialistId { get; private set; }
    public Guid ServiceId { get; private set; }
    public DateTimeOffset StartsAt { get; private set; }
    public DateTimeOffset EndsAt { get; private set; }

    // Checks every rule first, then creates. `now` comes from the handler's IDateTimeProvider, so the domain
    // never reads the clock itself.
    public static ErrorOr<Booking> Confirm(Guid id, Guid customerId, Guid specialistId, Guid serviceId,
        DateTimeOffset startsAt, DateTimeOffset endsAt, DateTimeOffset now)
    {
        var rules = BusinessRule.Check(
            new BookingMustEndAfterItStartsRule(startsAt, endsAt),
            new BookingCannotLastLongerThanEightHoursRule(startsAt, endsAt),
            new BookingCannotStartInThePastRule(startsAt, now));

        if (rules.IsError)
        {
            return rules.Errors;
        }

        return new Booking
        {
            Id = id,
            CustomerId = customerId,
            SpecialistId = specialistId,
            ServiceId = serviceId,
            StartsAt = startsAt,
            EndsAt = endsAt,
        };
    }
}
