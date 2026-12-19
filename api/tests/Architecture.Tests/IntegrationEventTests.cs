using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Wolverine.Attributes;

namespace Csiusa.Architecture.Tests;

// ADR-0004: between modules, and for outside effects such as email, communication goes through integration events.
//   api/src/BuildingBlocks/IntegrationEvents/   Csiusa.IntegrationEvents
//   └── Booking/                                one folder per publishing module
//       └── BookingConfirmed.cs
// The consumer's handler lives in its own module's Core, its error policy beside it in a static
// Configure(HandlerChain chain): retry with cooldowns, then the dead-letter table. An outside effect such as an
// email can repeat after a crash mid-send, so it must tolerate a duplicate.
//
// Returning a value and events together:
// - Every published event is named in the handler's signature, as a tuple item: (ErrorOr<Created> Result,
//   BookingConfirmed? Event). Wolverine hands the caller the item whose type matches its InvokeAsync<T>, and writes
//   every other non-null item to the Outbox in the handler's transaction. The signature shows what a use case
//   publishes, and a unit test checks the returned tuple without a bus.
// - To return real values, replace Created with a result record defined in Core beside the command
//   (ErrorOr<ConfirmBookingResult>); the endpoint invokes InvokeAsync<ErrorOr<ConfirmBookingResult>> and maps it.
// - OutgoingMessages takes the event's place only when the number or types of events vary between runs. An
//   injected IMessageBus.PublishAsync is the last resort: still transactional, but the effect no longer shows in
//   the signature.
// - Asking another module for data is a synchronous call through its Contracts (ADR-0008), never a query message.
// Every event also has an arrow in the README's diagrams (C4Tests).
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

    private static string IdentityOf(Type type) => type.GetCustomAttribute<MessageIdentityAttribute>()?.Alias ?? "";

    // Csiusa.IntegrationEvents.<Publisher>
    private static string PublisherOf(Type type) => type.Namespace?.Split('.').ElementAtOrDefault(2) ?? "";

    [GeneratedRegex("^[a-z][a-z0-9]*(\\.[a-z][a-z0-9-]*)+$")]
    private static partial Regex LowercaseDottedName();
}
