namespace Csiusa.Booking.Infra.Contracts;

// The possible starts, in local time. A Specialist must be chosen only when the week is confirmed.
public sealed record FreeTimesResponse(string Week, bool IsConfirmed, IReadOnlyList<DateTimeOffset> Times);
