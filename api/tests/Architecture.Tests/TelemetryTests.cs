using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Reflection;

namespace Csiusa.Architecture.Tests;

// ADR-0007, telemetry. A module's spans and metrics come from one public static <Module>Telemetry class in
// Core (Application, once split), in a feature folder, its ActivitySource and Meter both named Csiusa.<Module>, its metrics csiusa.<module>.<name>
// (BookingTelemetry, csiusa.booking.bookings.confirmed). Its spans are children of Wolverine's span for the message.
// Tags carry ids and error codes, never personal data; an expected failure (ErrorOr) is a tag, not an error status.
public sealed class TelemetryTests
{
    private const BindingFlags StaticFields =
        BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

    // "Every ActivitySource and Meter in the API is named Csiusa.<something>": ServiceDefaults exports Csiusa.*,
    // so any other name is silently never exported.
    [Fact]
    public void Every_source_and_meter_is_named_Csiusa_something()
    {
        var all = Codebase.Types.Concat(Codebase.TypesOf(Codebase.Host))
            .SelectMany(type => Values<ActivitySource>(type).Select(source => (type, source.Name))
                .Concat(Values<Meter>(type).Select(meter => (type, meter.Name))))
            .ToList();

        var wrong = all
            .Where(found => !found.Name.StartsWith("Csiusa.", StringComparison.Ordinal))
            .Select(found => $"{found.type.FullName}: {found.Name}");

        Assert.Contains(all, found => found.type.Name == "DatabaseMigrations");
        Assert.Empty(wrong);
    }

    // "A module's spans and metrics come from one public static <Module>Telemetry class in Core, its
    // ActivitySource and Meter both named Csiusa.<Module>, its metrics csiusa.<module>.<name>."
    [Fact]
    public void A_module_s_spans_and_metrics_come_from_its_Telemetry_class_in_Core()
    {
        var checkedAny = false;
        foreach (var module in Codebase.Modules)
        {
            var declaring = module.Types
                .Where(type => Values<ActivitySource>(type).Any() || Values<Meter>(type).Any() || Values<Instrument>(type).Any())
                .ToList();
            if (declaring.Count == 0)
            {
                continue;
            }

            checkedAny = true;
            var telemetry = Assert.Single(declaring);
            var name = $"Csiusa.{module.Name}";
            Assert.Equal($"{module.Name}Telemetry", telemetry.Name);
            Assert.Equal(module.Application, telemetry.Assembly);
            Assert.True(telemetry.IsInAFeatureFolder(module), $"{telemetry.FullName} is not in a feature folder of Core.");
            Assert.True(telemetry is { IsPublic: true, IsAbstract: true, IsSealed: true }, $"{telemetry.Name} is not public static.");
            Assert.All(Values<ActivitySource>(telemetry), source => Assert.Equal(name, source.Name));
            Assert.All(Values<Meter>(telemetry), meter => Assert.Equal(name, meter.Name));
            Assert.All(Values<Instrument>(telemetry), instrument =>
            {
                Assert.Equal(name, instrument.Meter.Name);
                Assert.StartsWith($"csiusa.{module.Name}.", instrument.Name, StringComparison.OrdinalIgnoreCase);
                Assert.DoesNotMatch("[A-Z]", instrument.Name);
            });
        }

        Assert.True(checkedAny, "No module declares telemetry, so this rule checks nothing.");
    }

    private static IEnumerable<T> Values<T>(Type type) => type.IsGenericTypeDefinition
        ? []
        : type.GetFields(StaticFields)
            .Where(field => typeof(T).IsAssignableFrom(field.FieldType))
            .Select(field => field.GetValue(null))
            .OfType<T>();
}
