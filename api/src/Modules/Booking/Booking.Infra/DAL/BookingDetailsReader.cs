using Csiusa.Booking.Application.Bookings;
using Csiusa.Booking.Application.WorkWeeks;
using Csiusa.Booking.Domain.Bookings;
using Csiusa.Booking.Infra.Market;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Csiusa.Booking.Infra.DAL;

public sealed class BookingDetailsReader(BookingDbContext db, ILocalTime localTime, IOptions<MarketOptions> market) : IBookingDetailsReader
{
    public async Task<BookingDetails?> FindForCustomerAsync(Guid customerId, Guid organizationId, Guid id,
        CancellationToken cancellationToken) =>
        (await ReadAsync(db.Bookings.Where(booking =>
            booking.Id == id && booking.CustomerId == customerId && booking.OrganizationId == organizationId), cancellationToken))
        .SingleOrDefault();

    public Task<IReadOnlyList<BookingDetails>> ListForCustomerAsync(Guid customerId, CancellationToken cancellationToken) =>
        ReadAsync(db.Bookings.Where(booking => booking.CustomerId == customerId), cancellationToken);

    public Task<IReadOnlyList<BookingDetails>> ListAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken) =>
        ReadAsync(db.Bookings.Where(booking => ids.Contains(booking.Id)), cancellationToken);

    public Task<IReadOnlyList<BookingDetails>> ListForOrganizationAsync(Guid organizationId, TimeSlot period,
        CancellationToken cancellationToken) =>
        ReadAsync(db.Bookings.Where(booking => booking.OrganizationId == organizationId
            && booking.StartsAt >= period.StartsAt && booking.StartsAt < period.EndsAt), cancellationToken);

    private async Task<IReadOnlyList<BookingDetails>> ReadAsync(IQueryable<Domain.Bookings.Booking> bookings,
        CancellationToken cancellationToken)
    {
        var currency = market.Value.Currency;
        // The filters hide what is deleted, but a Booking still shows its name.
        var found = await (
                from booking in bookings.IgnoreQueryFilters()
                join organization in db.Organizations on booking.OrganizationId equals organization.Id
                join service in db.Services on booking.ServiceId equals service.Id
                join chosen in db.Specialists on booking.SpecialistId equals chosen.Id into specialists
                from specialist in specialists.DefaultIfEmpty()
                orderby booking.StartsAt
                select new BookingDetails(booking.Id, organization.Id, organization.Profile.Name, booking.CustomerId,
                    service.Id, service.Name, service.Price, currency, booking.Status, booking.SpecialistId, specialist.Name,
                    booking.StartsAt, booking.EndsAt))
            .ToListAsync(cancellationToken);

        return [.. found.Select(booking => booking with
        {
            StartsAt = TimeZoneInfo.ConvertTime(booking.StartsAt, localTime.Zone),
            EndsAt = TimeZoneInfo.ConvertTime(booking.EndsAt, localTime.Zone),
        })];
    }
}
