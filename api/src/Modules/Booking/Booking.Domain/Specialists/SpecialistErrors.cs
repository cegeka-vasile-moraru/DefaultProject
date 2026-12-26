using ErrorOr;

namespace Csiusa.Booking.Domain.Specialists;

public static class SpecialistErrors
{
    public static readonly Error NotFound = Error.NotFound(
        code: "Specialist.NotFound",
        description: "This Organization has no such Specialist.");

    public static readonly Error UnknownService = Error.Validation(
        code: "Specialist.UnknownService",
        description: "A Specialist can only perform Services of their own Organization.");
}
