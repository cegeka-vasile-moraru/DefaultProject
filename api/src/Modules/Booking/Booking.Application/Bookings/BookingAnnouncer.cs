using Csiusa.Booking.Application.WorkWeeks;
using Csiusa.IntegrationEvents.Booking;
using Wolverine;

namespace Csiusa.Booking.Application.Bookings;

// The integration event for each change to a Booking, one per Booking. A handler returns them, so they go out through
// the Outbox if and only if the change is saved.
public sealed class BookingAnnouncer(IOrganizationNamesReader namesReader, ILocalTime localTime)
{
    public Task<OutgoingMessages> RequestedAsync(Domain.Bookings.Booking booking, CancellationToken cancellationToken) =>
        AnnounceAsync([booking], (names, about) => new BookingRequested(about.Id, about.CustomerId, names.Organization,
            names.Services[about.ServiceId], Local(about.StartsAt), Local(about.EndsAt)), cancellationToken);

    public Task<OutgoingMessages> ConfirmedAsync(IReadOnlyList<Domain.Bookings.Booking> bookings, CancellationToken cancellationToken) =>
        AnnounceAsync(bookings, (names, about) => new BookingConfirmed(about.Id, about.CustomerId, names.Organization,
            names.Services[about.ServiceId], SpecialistOf(about, names), Local(about.StartsAt), Local(about.EndsAt)), cancellationToken);

    public Task<OutgoingMessages> DeclinedAsync(Domain.Bookings.Booking booking, CancellationToken cancellationToken) =>
        AnnounceAsync([booking], (names, about) => new BookingDeclined(about.Id, about.CustomerId, names.Organization,
            names.Services[about.ServiceId], Local(about.StartsAt), Local(about.EndsAt)), cancellationToken);

    public Task<OutgoingMessages> CancelledAsync(IReadOnlyList<Domain.Bookings.Booking> bookings, CancellationToken cancellationToken) =>
        AnnounceAsync(bookings, (names, about) => new BookingCancelled(about.Id, about.CustomerId, names.Organization,
            names.Services[about.ServiceId], Local(about.StartsAt), Local(about.EndsAt)), cancellationToken);

    public Task<OutgoingMessages> SpecialistChangedAsync(Domain.Bookings.Booking booking, CancellationToken cancellationToken) =>
        AnnounceAsync([booking], (names, about) => new BookingSpecialistChanged(about.Id, about.CustomerId, names.Organization,
            names.Services[about.ServiceId], SpecialistOf(about, names), Local(about.StartsAt), Local(about.EndsAt)), cancellationToken);

    // All of one Organization.
    private async Task<OutgoingMessages> AnnounceAsync(IReadOnlyList<Domain.Bookings.Booking> bookings,
        Func<OrganizationNames, Domain.Bookings.Booking, object> toEvent, CancellationToken cancellationToken)
    {
        var messages = new OutgoingMessages();
        if (bookings.Count > 0)
        {
            var names = await namesReader.ReadAsync(bookings[0].OrganizationId, cancellationToken);
            messages.AddRange(bookings.Select(booking => toEvent(names, booking)));
        }

        return messages;
    }

    private static string SpecialistOf(Domain.Bookings.Booking booking, OrganizationNames names) =>
        booking.SpecialistId is { } specialistId
            ? names.Specialists[specialistId]
            : throw new InvalidOperationException($"Booking {booking.Id} has no Specialist to announce.");

    private DateTimeOffset Local(DateTimeOffset time) => TimeZoneInfo.ConvertTime(time, localTime.Zone);
}
