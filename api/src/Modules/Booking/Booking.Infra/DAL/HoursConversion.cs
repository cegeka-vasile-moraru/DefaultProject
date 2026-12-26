using System.Text.Json;
using Csiusa.Booking.Domain.WorkWeeks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Csiusa.Booking.Infra.DAL;

// A week's hours are always read and replaced together, so they are one jsonb column and not a table.
internal static class HoursConversion
{
    public static void StoredAsJson(this PropertyBuilder<IReadOnlyList<AvailableHours>> hours) => hours
        .HasColumnType("jsonb")
        .HasConversion(
            list => JsonSerializer.Serialize(list, JsonSerializerOptions.Default),
            json => JsonSerializer.Deserialize<List<AvailableHours>>(json, JsonSerializerOptions.Default)!,
            new ValueComparer<IReadOnlyList<AvailableHours>>(
                (left, right) => left!.SequenceEqual(right!),
                list => list.Aggregate(0, (hash, range) => HashCode.Combine(hash, range)),
                list => list));
}
