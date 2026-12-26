using Csiusa.Booking.Domain.Bookings;

namespace Csiusa.Booking.Application.Bookings;

public interface IBookingDetailsReader
{
    // Only the Customer's own (ADR-0011).
    Task<BookingDetails?> FindForCustomerAsync(Guid customerId, Guid organizationId, Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<BookingDetails>> ListForCustomerAsync(Guid customerId, CancellationToken cancellationToken);

    Task<IReadOnlyList<BookingDetails>> ListAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);

    // Everyone's, for who runs the Organization (ADR-0012).
    Task<IReadOnlyList<BookingDetails>> ListForOrganizationAsync(Guid organizationId, TimeSlot period, CancellationToken cancellationToken);
}
