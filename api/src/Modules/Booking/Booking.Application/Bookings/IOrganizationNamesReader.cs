namespace Csiusa.Booking.Application.Bookings;

public interface IOrganizationNamesReader
{
    Task<OrganizationNames> ReadAsync(Guid organizationId, CancellationToken cancellationToken);
}
