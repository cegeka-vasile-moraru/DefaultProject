namespace DefaultProject.Modules.Booking.Domain;

// Placeholder shape: the real aggregate boundary is still open
// ("Decide Booking aggregate boundaries"). Keep it thin until that lands.
public sealed class Booking
{
    private Booking() { }

    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }
    public Guid SpecialistId { get; private set; }
    public Guid ServiceId { get; private set; }
    public DateTimeOffset StartsAt { get; private set; }
    public DateTimeOffset EndsAt { get; private set; }

    public static Booking Confirm(Guid id, Guid customerId, Guid specialistId, Guid serviceId,
        DateTimeOffset startsAt, DateTimeOffset endsAt)
    {
        if (endsAt <= startsAt)
        {
            throw new ArgumentException("A TimeSlot must end after it starts.", nameof(endsAt));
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
