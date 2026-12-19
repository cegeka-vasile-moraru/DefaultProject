using Csiusa.Booking.Core.Application;
using Csiusa.Time;
using ErrorOr;
using Microsoft.Extensions.Time.Testing;

namespace Csiusa.Booking.Tests;

// What every Booking test starts from: a fixed "now" and a valid Booking a day later. A test changes only the
// values it is about (`ValidCommand() with { EndsAt = ... }`), so what it checks is all it shows.
internal static class BookingTestData
{
    // Far from the real date, so no test depends on when it runs.
    public static readonly DateTimeOffset Now = new(2030, 1, 7, 9, 0, 0, TimeSpan.Zero);

    public static readonly Guid CustomerId = new("11111111-1111-1111-1111-111111111111");
    public static readonly Guid SpecialistId = new("22222222-2222-2222-2222-222222222222");
    public static readonly Guid ServiceId = new("33333333-3333-3333-3333-333333333333");

    public static readonly DateTimeOffset StartsAt = Now.AddDays(1);
    public static readonly DateTimeOffset EndsAt = StartsAt.AddMinutes(30);

    // The handler's clock, stopped at Now. Advance the FakeTimeProvider under it to move time on.
    public static IDateTimeProvider FixedClock(FakeTimeProvider? time = null) =>
        new DateTimeProvider(time ?? new FakeTimeProvider(Now));

    public static ConfirmBooking ValidCommand() =>
        new(Guid.NewGuid(), CustomerId, SpecialistId, ServiceId, StartsAt, EndsAt);

    // The domain call the handler makes, with the command's values.
    public static ErrorOr<Core.Domain.Bookings.Booking> ConfirmAt(this ConfirmBooking command, DateTimeOffset now) =>
        Core.Domain.Bookings.Booking.Confirm(command.BookingId, command.CustomerId, command.SpecialistId,
            command.ServiceId, command.StartsAt, command.EndsAt, now);

    public static string[] Codes<T>(this ErrorOr<T> result) => [.. result.Errors.Select(error => error.Code)];
}
