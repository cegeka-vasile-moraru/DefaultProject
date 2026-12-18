using Csiusa.Booking.Core.Domain;
using Microsoft.EntityFrameworkCore;

namespace Csiusa.Booking.Infra.DAL;

public sealed class BookingRepository(BookingDbContext db) : IBookingRepository
{
    // Saving is the handler pipeline's job: Wolverine calls SaveChanges inside the Outbox transaction.
    public void Add(Core.Domain.Booking booking) => db.Bookings.Add(booking);

    public Task<Core.Domain.Booking?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        db.Bookings.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
}
