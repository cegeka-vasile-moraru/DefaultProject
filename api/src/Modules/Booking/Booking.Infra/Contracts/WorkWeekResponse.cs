namespace Csiusa.Booking.Infra.Contracts;

public sealed record WorkWeekResponse(
    string Week,
    DateOnly Monday,
    bool IsConfirmed,
    IReadOnlyList<SpecialistHoursResponse> Specialists,
    IReadOnlyList<BookingResponse> Bookings);
