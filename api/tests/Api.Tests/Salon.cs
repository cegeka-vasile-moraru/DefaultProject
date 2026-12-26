using System.Net.Http.Json;
using Csiusa.Booking.Infra.Contracts;

namespace Csiusa.Api.Tests;

// An Organization ready to be booked: Ana performs its half-hour, default Haircut and works Monday to Friday from 9 to
// 17, local time, in the confirmed week of ApiFactory.Now.
internal sealed record Salon(Guid Id, Guid Haircut, Guid Ana)
{
    public const string Week = "2030-W02";

    public static readonly DateOnly Monday = new(2030, 1, 7);

    // Tuesday, 11:00 local time.
    public static readonly DateTimeOffset Tomorrow = ApiFactory.Now.AddDays(1);

    public string Bookings => $"/organizations/{Id}/bookings";

    public string Manage => $"/organizations/{Id}/manage";

    public static async Task<Salon> OpenAsync(HttpClient client, bool isWeekConfirmed = true)
    {
        var id = await client.CreateOrganizationAsync();
        var haircut = await client.AddServiceAsync(id, isDefault: true);
        var ana = await client.AddSpecialistAsync(id, "Ana", haircut);
        await client.SetHoursAsync(id, Week, ana, WorkingDays(9, 17));
        if (isWeekConfirmed)
        {
            await client.ConfirmWeekAsync(id, Week);
        }

        return new Salon(id, haircut, ana);
    }

    public static HoursRange[] WorkingDays(int from, int to) =>
        [.. Enumerable.Range(0, 5).Select(day => new HoursRange(Monday.AddDays(day), new TimeOnly(from, 0), new TimeOnly(to, 0)))];

    public BookRequest NewBooking() => new(Guid.NewGuid(), Haircut, Ana, Tomorrow);

    // Without a Specialist, as in a week that is not confirmed yet.
    public BookRequest NewRequest() => NewBooking() with { SpecialistId = null };

    public async Task<BookingResponse> BookAsync(HttpClient client, BookRequest? request = null)
    {
        request ??= NewBooking();
        (await client.PostAsJsonAsync(Bookings, request)).EnsureSuccessStatusCode();
        return (await client.GetFromJsonAsync<BookingResponse>($"{Bookings}/{request.BookingId}"))!;
    }
}
