namespace Csiusa.Booking.Infra.Contracts;

// The whole week of one Specialist: a day without a range is a day off.
public sealed record SetSpecialistHoursRequest(IReadOnlyList<HoursRange> Hours, bool CancelBookings = false);
