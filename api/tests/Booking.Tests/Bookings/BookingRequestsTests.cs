using Csiusa.Booking.Domain.Bookings;
using Csiusa.Booking.Domain.Services;
using Csiusa.Booking.Domain.Specialists;
using Csiusa.Booking.Domain.WorkWeeks;
using static Csiusa.Booking.Tests.BookingTestData;

namespace Csiusa.Booking.Tests.Bookings;

// Booking.Request, and what becomes of the requests when their week is confirmed.
public sealed class BookingRequestsTests
{
    private static readonly Specialist Bogdan = Specialist.Create(Guid.NewGuid(), OrganizationId, "Bogdan", [Haircut.Id]);

    private readonly List<Domain.Bookings.Booking> _bookings = [];

    [Fact]
    public void A_request_holds_the_free_specialist_with_the_fewest_bookings_that_week()
    {
        var schedule = Schedule(HoursOf(Ana, 9, 13), HoursOf(Bogdan, 9, 13));

        var first = Add(Request(At(9), schedule, 0, Ana, Bogdan).Value);
        var second = Add(Request(At(11), schedule, 0, Ana, Bogdan).Value);

        Assert.Equal((BookingStatus.Requested, null, Ana.Id), (first.Status, first.SpecialistId, first.HeldSpecialistId));
        Assert.Equal(Bogdan.Id, second.HeldSpecialistId);
    }

    [Fact]
    public void A_time_can_be_requested_as_often_as_there_are_specialists()
    {
        var schedule = Schedule(HoursOf(Ana, 9, 13), HoursOf(Bogdan, 9, 13));
        Add(Request(At(9), schedule, 0, Ana, Bogdan).Value);
        Add(Request(At(9), schedule, 0, Ana, Bogdan).Value);

        Assert.Equal([BookingErrors.NobodyFree.Code], Request(At(9), schedule, 0, Ana, Bogdan).Codes());
    }

    [Fact]
    public void Only_a_default_service_can_be_requested()
    {
        var colouring = Service.Create(Guid.NewGuid(), OrganizationId, "Colouring", 900, 30, isDefault: false);
        var ana = Specialist.Create(Guid.NewGuid(), OrganizationId, "Ana", [colouring.Id]);

        var request = Domain.Bookings.Booking.Request(Guid.NewGuid(), Guid.NewGuid(), colouring, [ana], At(9),
            Schedule(HoursOf(ana, 9, 13)), Now);

        Assert.Equal([BookingErrors.ServiceNotDefault.Code], request.Codes());
    }

    [Fact]
    public void Confirming_the_week_confirms_a_request_that_still_fits_with_who_held_it()
    {
        var request = Add(Request(At(9), Schedule(HoursOf(Ana, 9, 13)), 0, Ana).Value);

        var confirmed = BookingRequests.Confirm(_bookings, [Ana, Bogdan], Schedule(HoursOf(Ana, 9, 13), HoursOf(Bogdan, 9, 13)), Now);

        Assert.Equal([request], confirmed);
        Assert.Equal((BookingStatus.Confirmed, Ana.Id, null), (request.Status, request.SpecialistId, request.HeldSpecialistId));
    }

    // The older one lost its Specialist, but may not push out a newer one that keeps theirs.
    [Fact]
    public void A_request_that_lost_its_specialist_moves_to_another_who_is_still_free()
    {
        var proposed = Schedule(HoursOf(Ana, 9, 13), HoursOf(Bogdan, 9, 13));
        var older = Add(Request(At(9), proposed, 0, Ana).Value);
        var newer = Add(Request(At(9), proposed, 1, Bogdan).Value);
        var alone = Add(Request(At(11), proposed, 2, Ana).Value);

        var confirmed = BookingRequests.Confirm(_bookings, [Ana, Bogdan], Schedule(HoursOf(Bogdan, 9, 13)), Now);

        Assert.Equal([newer, alone], confirmed);
        Assert.Equal((Bogdan.Id, Bogdan.Id), (newer.SpecialistId, alone.SpecialistId));
        Assert.Equal((BookingStatus.Requested, null, null), (older.Status, older.SpecialistId, older.HeldSpecialistId));
    }

    [Fact]
    public void Of_two_requests_for_the_last_free_time_the_oldest_gets_it()
    {
        var carmen = Specialist.Create(Guid.NewGuid(), OrganizationId, "Carmen", [Haircut.Id]);
        var proposed = Schedule(HoursOf(Ana, 9, 13), HoursOf(Bogdan, 9, 13));
        var newer = Add(Request(At(9), proposed, 5, Ana).Value);
        var older = Add(Request(At(9), proposed, 1, Bogdan).Value);

        BookingRequests.Confirm(_bookings, [Ana, Bogdan, carmen], Schedule(HoursOf(carmen, 9, 13)), Now);

        Assert.Equal((carmen.Id, BookingStatus.Requested), (older.SpecialistId, newer.Status));
    }

    [Fact]
    public void An_inactive_specialist_keeps_no_request()
    {
        var request = Add(Request(At(9), Schedule(HoursOf(Ana, 9, 13)), 0, Ana).Value);
        var inactive = Specialist.Create(Ana.Id, OrganizationId, "Ana", [Haircut.Id]);
        inactive.Update("Ana", [Haircut.Id], isActive: false);

        Assert.Empty(BookingRequests.Confirm(_bookings, [inactive], Schedule(HoursOf(Ana, 9, 13)), Now));
        Assert.Null(request.HeldSpecialistId);
    }

    [Fact]
    public void A_request_is_answered_once_and_before_it_starts()
    {
        var schedule = Schedule(HoursOf(Ana, 9, 13));
        var assigned = Add(Request(At(9), schedule, 0, Ana).Value);
        var late = Add(Request(At(10), schedule, 0, Ana).Value);

        // Held by Ana herself, which does not stand in the way of giving it to her.
        Assert.False(assigned.Assign(Ana, schedule, Now).IsError);
        Assert.Equal([BookingErrors.NotRequested.Code], assigned.Assign(Ana, schedule, Now).Codes());
        Assert.Equal([BookingErrors.NotRequested.Code], assigned.Decline().Codes());
        Assert.Equal([BookingErrors.AlreadyStarted.Code], late.Assign(Ana, schedule, At(10)).Codes());
    }

    [Fact]
    public void A_declined_request_frees_the_time_it_held()
    {
        var schedule = Schedule(HoursOf(Ana, 9, 13));
        var request = Add(Request(At(9), schedule, 0, Ana).Value);

        request.Decline();

        Assert.Equal((BookingStatus.Declined, null), (request.Status, request.HeldSpecialistId));
        Assert.False(schedule.IsTaken(Ana.Id, request.TimeSlot));
    }

    // Sees every Booking added later, as a use case's own schedule does.
    private WeekSchedule Schedule(params AvailableHours[] hours) => new(hours, _bookings, TimeZoneInfo.Utc);

    private Domain.Bookings.Booking Add(Domain.Bookings.Booking booking)
    {
        _bookings.Add(booking);
        return booking;
    }
}
