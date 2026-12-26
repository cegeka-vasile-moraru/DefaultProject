namespace Csiusa.Booking.Domain.WorkWeeks;

public static class TimeZones
{
    public static DateOnly DateOf(this TimeZoneInfo zone, DateTimeOffset instant) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, zone).DateTime);
}
