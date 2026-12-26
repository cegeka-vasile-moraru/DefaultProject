namespace Csiusa.Booking.Domain.Bookings;

// A period of real time, kept in UTC: the local clock skips or repeats an hour twice a year.
public readonly record struct TimeSlot
{
    public TimeSlot(DateTimeOffset startsAt, DateTimeOffset endsAt)
    {
        StartsAt = startsAt.ToUniversalTime();
        EndsAt = endsAt.ToUniversalTime();
    }

    public DateTimeOffset StartsAt { get; }
    public DateTimeOffset EndsAt { get; }

    // One may start when the other ends.
    public bool Overlaps(TimeSlot other) => StartsAt < other.EndsAt && other.StartsAt < EndsAt;

    public bool Contains(TimeSlot other) => StartsAt <= other.StartsAt && other.EndsAt <= EndsAt;
}
