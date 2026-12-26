using Csiusa.Booking.Domain.Bookings;

namespace Csiusa.Booking.Domain.WorkWeeks;

public static class TimeZones
{
    public static DateOnly DateOf(this TimeZoneInfo zone, DateTimeOffset instant) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, zone).DateTime);

    public static TimeSlot TimeSlotOf(this TimeZoneInfo zone, IsoWeek week) => new(
        zone.FirstInstantOf(week.Monday.ToDateTime(TimeOnly.MinValue)),
        zone.FirstInstantOf(week.Sunday.AddDays(1).ToDateTime(TimeOnly.MinValue)));

    // Everything the clock shows between From and To: an hour it repeats counts twice, one it skips not at all.
    internal static TimeSlot TimeSlotOf(this TimeZoneInfo zone, AvailableHours hours) => new(
        zone.FirstInstantOf(hours.Date.ToDateTime(hours.From)),
        zone.LastInstantOf(hours.Date.ToDateTime(hours.To)));

    private static DateTimeOffset FirstInstantOf(this TimeZoneInfo zone, DateTime local) =>
        zone.IsAmbiguousTime(local)
            ? new DateTimeOffset(local, zone.GetAmbiguousTimeOffsets(local).Max())
            : zone.LastInstantOf(local);

    private static DateTimeOffset LastInstantOf(this TimeZoneInfo zone, DateTime local)
    {
        // A time the clock skips stands for the moment it goes on.
        while (zone.IsInvalidTime(local))
        {
            local = local.AddMinutes(1);
        }

        return new DateTimeOffset(local, zone.IsAmbiguousTime(local)
            ? zone.GetAmbiguousTimeOffsets(local).Min()
            : zone.GetUtcOffset(local));
    }
}
