namespace Csiusa.Booking.Domain.Bookings;

// What the Booking use cases need from storage. Booking.Infra/DAL implements it with EF Core.
public interface IBookingRepository
{
    void Add(Booking booking);

    // Those that start in this period, at every Specialist of the Organization.
    Task<IReadOnlyList<Booking>> ListAsync(Guid organizationId, TimeSlot period, CancellationToken cancellationToken);
}
