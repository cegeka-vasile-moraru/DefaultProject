namespace Csiusa.Booking.Domain.WorkWeeks;

public interface IWorkWeekRepository
{
    // To read only: null when nothing was entered for this week yet.
    Task<WorkWeek?> FindAsync(Guid organizationId, IsoWeek week, CancellationToken cancellationToken);

    // To change it, or to rely on it while changing its Bookings: starts the week if needed, and makes every other
    // use case that locks it wait until this one commits. Call it before reading anything the decision rests on.
    // Null when there is no such Organization.
    Task<WorkWeek?> LockAsync(Guid organizationId, IsoWeek week, CancellationToken cancellationToken);

    // To read only: the latest confirmed week before this one, whose hours it proposes.
    Task<WorkWeek?> FindLastConfirmedBeforeAsync(Guid organizationId, IsoWeek week, CancellationToken cancellationToken);
}
