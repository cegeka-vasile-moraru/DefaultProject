using Csiusa.Booking.Core.Bookings;
using Microsoft.EntityFrameworkCore;

namespace Csiusa.Booking.Infra.DAL;

public sealed class BookingRepository(BookingDbContext db) : IBookingRepository
{
    // Saving is the handler pipeline's job: Wolverine calls SaveChanges inside the Outbox transaction.
    public void Add(Core.Bookings.Booking booking) => db.Bookings.Add(booking);

    public Task<Core.Bookings.Booking?> FindAsync(Guid id, Guid customerId, CancellationToken cancellationToken) =>
        db.Bookings.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id && b.CustomerId == customerId, cancellationToken);
}
