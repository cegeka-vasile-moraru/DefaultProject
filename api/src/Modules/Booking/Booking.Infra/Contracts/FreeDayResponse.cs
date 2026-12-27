namespace Csiusa.Booking.Infra.Contracts;

public sealed record FreeDayResponse(DateOnly Date, bool IsConfirmed, IReadOnlyList<FreeTimeResponse> Times,
    IReadOnlyList<BookedTimeResponse> Booked);
