using Csiusa.Booking.Domain.Bookings;

namespace Csiusa.Booking.Tests.Bookings;

// IBookingRepository without a database: keeps what a handler adds, so a test can look.
internal sealed class InMemoryBookingRepository : IBookingRepository
{
    private readonly List<Domain.Bookings.Booking> _added = [];

    public IReadOnlyList<Domain.Bookings.Booking> Added => _added;

    public void Add(Domain.Bookings.Booking booking) => _added.Add(booking);

    public Task<Domain.Bookings.Booking?> FindAsync(Guid id, Guid customerId, CancellationToken cancellationToken) =>
        Task.FromResult(_added.Find(booking => booking.Id == id && booking.CustomerId == customerId));
}
