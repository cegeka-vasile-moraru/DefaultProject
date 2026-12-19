using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Wolverine.Attributes;

namespace Csiusa.Architecture.Tests;

// module-structure.md, "Integration events" and "Returning a value and events together", and the event
// catalog in integration-events.md.
//   api/src/BuildingBlocks/IntegrationEvents/   Csiusa.IntegrationEvents
//   └── Booking/                                one folder per publishing module
//       └── BookingConfirmed.cs
public sealed partial class IntegrationEventTests
{
    // Past participles that don't end in -ed. Add one here when an event needs it.
    private static readonly string[] IrregularPastTenses =
        ["Begun", "Built", "Done", "Given", "Held", "Kept", "Lost", "Made", "Paid", "Sent", "Sold", "Taken"];

    private static IReadOnlyList<Type> Events => Codebase.TypesOf(Codebase.IntegrationEvents);

    // "Only integration event records belong in this project: no logic, no DTOs, no helpers."
    [Fact]
    public void IntegrationEvents_holds_only_sealed_event_records_without_logic()
    {
        var notEvents = Events
            .Where(type => !type.IsSealed || !type.IsRecord() || type.GetCustomAttribute<MessageIdentityAttribute>() is null)
            .Select(type => type.FullName);
        var logic = Events.SelectMany(type => type
            .GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Where(method => !method.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false))
            .Select(method => $"{type.Name}.{method.Name}"));

        Assert.NotEmpty(Events);
        Assert.Empty(notEvents);
        Assert.Empty(logic);
    }

    // "The folder names the publisher. Booking/ holds what the Booking module publishes."
    [Fact]
    public void Every_event_sits_in_the_folder_of_the_module_that_publishes_it()
    {
        var homeless = Events
            .Where(type => !Codebase.Modules.Any(module => type.Namespace == $"Csiusa.IntegrationEvents.{module.Name}"))
            .Select(type => type.FullName);

        Assert.Empty(homeless);
    }

    [Fact]
    public void A_module_publishes_only_the_events_in_its_own_folder()
    {
        var foreign = Handlers.HandleMethods.SelectMany(found => Handlers.ResultItems(found.Handle)
            .Select(item => item.Type)
            .Where(type => type.IsIntegrationEvent() && type.Namespace != $"Csiusa.IntegrationEvents.{found.Module.Name}")
            .Select(type => $"{Handlers.Describe(found.Handle)} publishes {type.FullName}"));

        Assert.Empty(foreign);
    }

    // "Every event has a stable identity, [MessageIdentity("<module>.<event>")] (booking.confirmed). It is the
    // name stored with the message in the Outbox and Inbox, so moving or renaming the type never strands
    // messages in flight."
    [Fact]
    public void Every_event_has_a_unique_lowercase_identity_that_starts_with_its_publisher()
    {
        var identities = Events
            .Select(type => (Event: type, Identity: IdentityOf(type)))
            .ToList();

        var malformed = identities
            .Where(found => !LowercaseDottedName().IsMatch(found.Identity)
                || !found.Identity.StartsWith($"{PublisherOf(found.Event)}.", StringComparison.OrdinalIgnoreCase))
            .Select(found => $"{found.Event.Name}: \"{found.Identity}\"");
        var duplicated = identities.GroupBy(found => found.Identity, StringComparer.Ordinal)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key);

        Assert.Empty(malformed);
        Assert.Empty(duplicated);
    }

    // "Events are facts in the past tense (BookingConfirmed)."
    [Fact]
    public void Events_are_named_in_the_past_tense()
    {
        var notPast = Events
            .Where(type => !type.Name.EndsWith("ed", StringComparison.Ordinal)
                && !IrregularPastTenses.Any(past => type.Name.EndsWith(past, StringComparison.Ordinal)))
            .Select(type => type.Name);

        Assert.Empty(notPast);
    }

    // "carrying ids and the values a consumer needs, never domain objects": a consumer never depends on the
    // publisher's Core.
    [Fact]
    public void Events_carry_ids_and_values_never_domain_objects()
    {
        var notValues = Events.SelectMany(type => type.PropertyTypes()
            .Where(property => property.Assembly != typeof(object).Assembly && property.Assembly != Codebase.IntegrationEvents)
            .Select(property => $"{type.Name} carries {property.FullName}"));

        Assert.Empty(notValues);
    }

    // "A result type is never an integration event type": the item matching InvokeAsync<T> goes to the
    // caller only, so the event would never be published.
    [Fact]
    public void A_handler_s_ErrorOr_result_is_never_an_integration_event()
    {
        var swallowed = Handlers.HandleMethods.SelectMany(found => Handlers.ResultItems(found.Handle)
            .Where(item => item.Type.IsErrorOr() && item.Type.GetGenericArguments()[0].IsIntegrationEvent())
            .Select(_ => Handlers.Describe(found.Handle)));

        Assert.Empty(swallowed);
    }

    // "Every event has an entry in integration-events.md: its flow (trigger → publishing handler → Outbox →
    // each consuming handler) and each module's effect. Adding an event, a publisher or a handler updates
    // the entry in the same commit."
    [Fact]
    public void The_event_catalog_has_one_entry_per_event()
    {
        var documented = CatalogEntries().Select(entry => $"{entry.Identity}: {entry.Type}").Order(StringComparer.Ordinal);
        var events = Events.Select(type => $"{IdentityOf(type)}: {type.Name}").Order(StringComparer.Ordinal);

        Assert.Equal(events, documented);
    }

    // A publisher is found by its signature, so an event sent through OutgoingMessages or IMessageBus is not.
    [Fact]
    public void A_catalog_entry_names_every_handler_that_publishes_or_handles_its_event()
    {
        var entries = CatalogEntries().ToDictionary(entry => entry.Identity, entry => entry.Body, StringComparer.Ordinal);
        var handlers = Handlers.HandleMethods
            .SelectMany(found => Events
                .Where(type => Handlers.MessageOf(found.Handle) == type
                    || Handlers.ResultItems(found.Handle).Any(item => item.Type == type))
                .Select(type => (Identity: IdentityOf(type), Handler: $"{found.Handle.DeclaringType!.Name} ({found.Module.Name})")))
            .ToList();

        var missing = handlers
            .Where(found => !entries.TryGetValue(found.Identity, out var body) || !body.Contains(found.Handler, StringComparison.Ordinal))
            .Select(found => $"{found.Identity}: {found.Handler}");

        Assert.NotEmpty(handlers);
        Assert.Empty(missing);
    }

    private static string IdentityOf(Type type) => type.GetCustomAttribute<MessageIdentityAttribute>()?.Alias ?? "";

    // Csiusa.IntegrationEvents.<Publisher>
    private static string PublisherOf(Type type) => type.Namespace?.Split('.').ElementAtOrDefault(2) ?? "";

    private static IEnumerable<(string Identity, string Type, string Body)> CatalogEntries() =>
        CatalogEntry().Matches(File.ReadAllText(Path.Combine(Codebase.Root, "docs", "architecture", "integration-events.md")))
            .Select(match => (match.Groups["identity"].Value, match.Groups["type"].Value, match.Groups["body"].Value));

    [GeneratedRegex("^[a-z][a-z0-9]*(\\.[a-z][a-z0-9-]*)+$")]
    private static partial Regex LowercaseDottedName();

    // "## `booking.confirmed`: `BookingConfirmed`" and the entry up to the next heading. The template's
    // placeholder heading doesn't match.
    [GeneratedRegex(@"^## `(?<identity>[a-z0-9.-]+)`: `(?<type>\w+)`[ \t]*\r?$(?<body>(?:(?!^## )[\s\S])*)", RegexOptions.Multiline)]
    private static partial Regex CatalogEntry();
}
