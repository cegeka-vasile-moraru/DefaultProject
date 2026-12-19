using Csiusa.Booking.Core.Domain.Bookings;

namespace Csiusa.Booking.Tests.Application;

// IBookingRepository without a database: keeps what a handler adds, so a test can look.
internal sealed class InMemoryBookingRepository : IBookingRepository
{
    private readonly List<Core.Domain.Bookings.Booking> _added = [];

    public IReadOnlyList<Core.Domain.Bookings.Booking> Added => _added;

    public void Add(Core.Domain.Bookings.Booking booking) => _added.Add(booking);

    public Task<Core.Domain.Bookings.Booking?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(_added.Find(booking => booking.Id == id));
}
