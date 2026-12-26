using Csiusa.Booking.Domain.Bookings;
using Microsoft.EntityFrameworkCore;

namespace Csiusa.Booking.Infra.DAL;

public sealed class BookingRepository(BookingDbContext db) : IBookingRepository
{
    // Saving is the handler pipeline's job: Wolverine calls SaveChanges inside the Outbox transaction.
    public void Add(Domain.Bookings.Booking booking) => db.Bookings.Add(booking);

    public Task<Domain.Bookings.Booking?> FindAsync(Guid organizationId, Guid id, CancellationToken cancellationToken) =>
        db.Bookings.AsNoTracking()
            .FirstOrDefaultAsync(booking => booking.Id == id && booking.OrganizationId == organizationId, cancellationToken);

    public async Task<IReadOnlyList<Domain.Bookings.Booking>> ListAsync(Guid organizationId, TimeSlot period,
        CancellationToken cancellationToken) =>
        await db.Bookings
            .Where(booking => booking.OrganizationId == organizationId
                && booking.StartsAt >= period.StartsAt && booking.StartsAt < period.EndsAt)
            .ToListAsync(cancellationToken);
}
