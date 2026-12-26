namespace Csiusa.Booking.Application.WorkWeeks;

// The time zone the hours of every Organization are in.
public interface ILocalTime
{
    TimeZoneInfo Zone { get; }
}
