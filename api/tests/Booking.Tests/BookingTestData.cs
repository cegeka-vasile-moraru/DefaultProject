using Csiusa.Booking.Domain.Services;
using Csiusa.Booking.Domain.Specialists;
using Csiusa.Booking.Domain.WorkWeeks;
using ErrorOr;

namespace Csiusa.Booking.Tests;

// What the tests start from: a Monday morning, a half-hour Service and Ana, who performs it and works that day from 9
// to 13 and from 14 to 18. Times are UTC, except where a test is about the local clock.
internal static class BookingTestData
{
    // Far from the real date, so no test depends on when it runs.
    public static readonly DateTimeOffset Now = new(2030, 1, 7, 7, 0, 0, TimeSpan.Zero);

    public static readonly DateOnly Today = DateOnly.FromDateTime(Now.DateTime);

    public static readonly Guid OrganizationId = new("11111111-1111-1111-1111-111111111111");

    public static readonly Service Haircut = Service.Create(Guid.NewGuid(), OrganizationId, "Haircut", 250, 30, isDefault: true);

    public static readonly Specialist Ana = Specialist.Create(Guid.NewGuid(), OrganizationId, "Ana", [Haircut.Id]);

    public static DateTimeOffset At(int hour, int minute = 0) => new(2030, 1, 7, hour, minute, 0, TimeSpan.Zero);

    public static WeekSchedule Schedule(params Domain.Bookings.Booking[] bookings) =>
        new([HoursOf(Ana, 9, 13), HoursOf(Ana, 14, 18)], bookings, TimeZoneInfo.Utc);

    public static AvailableHours HoursOf(Specialist specialist, int from, int to) =>
        new(specialist.Id, Today, new TimeOnly(from, 0), new TimeOnly(to, 0));

    public static ErrorOr<Domain.Bookings.Booking> Book(DateTimeOffset startsAt, WeekSchedule? schedule = null,
        Specialist? specialist = null) =>
        Domain.Bookings.Booking.Confirm(Guid.NewGuid(), Guid.NewGuid(), Haircut, specialist ?? Ana, startsAt,
            schedule ?? Schedule(), Now);

    // A request made `minutes` after Now, which holds whoever is free.
    public static ErrorOr<Domain.Bookings.Booking> Request(DateTimeOffset startsAt, WeekSchedule schedule, int minutes = 0,
        params Specialist[] specialists) =>
        Domain.Bookings.Booking.Request(Guid.NewGuid(), Guid.NewGuid(), Haircut, specialists, startsAt, schedule, Now.AddMinutes(minutes));

    public static string[] Codes<T>(this ErrorOr<T> result) => [.. result.Errors.Select(error => error.Code)];
}
