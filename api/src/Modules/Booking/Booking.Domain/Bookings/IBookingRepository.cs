namespace Csiusa.Booking.Domain.Bookings;

// What the Booking use cases need from storage. Booking.Infra/DAL implements it with EF Core.
public interface IBookingRepository
{
    void Add(Booking booking);

    // To read only: its state can still change until the week it starts in is locked.
    Task<Booking?> FindAsync(Guid organizationId, Guid id, CancellationToken cancellationToken);

    // Those that start in this period, at every Specialist of the Organization.
    Task<IReadOnlyList<Booking>> ListAsync(Guid organizationId, TimeSlot period, CancellationToken cancellationToken);
}
