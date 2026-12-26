using ErrorOr;

namespace Csiusa.Booking.Domain.Services;

public static class ServiceErrors
{
    public static readonly Error NotFound = Error.NotFound(
        code: "Service.NotFound",
        description: "This Organization has no such Service.");
}
