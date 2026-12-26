using Csiusa.Booking.Domain.WorkWeeks;
using Microsoft.EntityFrameworkCore;

namespace Csiusa.Booking.Infra.DAL;

public sealed class WorkWeekRepository(BookingDbContext db) : IWorkWeekRepository
{
    public Task<WorkWeek?> FindAsync(Guid organizationId, IsoWeek week, CancellationToken cancellationToken) =>
        db.WorkWeeks.AsNoTracking()
            .FirstOrDefaultAsync(workWeek => workWeek.OrganizationId == organizationId && workWeek.Monday == week.Monday, cancellationToken);

    public async Task<WorkWeek?> LockAsync(Guid organizationId, IsoWeek week, CancellationToken cancellationToken)
    {
        // Wolverine opens one before every handler. Without it the lock would end with this query, and protect nothing.
        if (db.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException("A WorkWeek can only be locked inside a transaction.");
        }

        // Of two use cases starting the same week, the second waits here for the first and then finds its row.
        await db.Database.ExecuteSqlAsync(
            $$"""
            INSERT INTO booking.work_weeks ("Id", "OrganizationId", "Monday", "IsConfirmed", "Hours", "EnteredFor", "HoursWhenConfirmed")
            SELECT {{Guid.CreateVersion7()}}, "Id", {{week.Monday}}, false, '[]', ARRAY[]::uuid[], '[]'
            FROM booking.organizations WHERE "Id" = {{organizationId}}
            ON CONFLICT DO NOTHING
            """, cancellationToken);

        var locked = await db.WorkWeeks
            .FromSql($"""SELECT * FROM booking.work_weeks WHERE "OrganizationId" = {organizationId} AND "Monday" = {week.Monday} FOR UPDATE""")
            .ToListAsync(cancellationToken);
        return locked.SingleOrDefault();
    }

    public Task<WorkWeek?> FindLastConfirmedBeforeAsync(Guid organizationId, IsoWeek week, CancellationToken cancellationToken) =>
        db.WorkWeeks.AsNoTracking()
            .Where(workWeek => workWeek.OrganizationId == organizationId && workWeek.IsConfirmed && workWeek.Monday < week.Monday)
            .OrderByDescending(workWeek => workWeek.Monday)
            .FirstOrDefaultAsync(cancellationToken);
}
