using ErrorOr;

namespace Csiusa.Booking.Domain.Organizations;

public static class OrganizationErrors
{
    public static readonly Error NotFound = Error.NotFound(
        code: "Organization.NotFound",
        description: "There is no such Organization.");

    public static readonly Error Inactive = Error.Conflict(
        code: "Organization.Inactive",
        description: "This Organization takes no Bookings at the moment.");
}
