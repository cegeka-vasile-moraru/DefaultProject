namespace Csiusa.Booking.Core.Domain.Bookings;

// What the Booking use cases need from storage. Booking.Infra/DAL implements it with EF Core.
public interface IBookingRepository
{
    void Add(Booking booking);

    Task<Booking?> FindAsync(Guid id, CancellationToken cancellationToken);
}
