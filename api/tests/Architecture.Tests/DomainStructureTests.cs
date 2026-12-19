using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Csiusa.DomainModel;
using ErrorOr;

namespace Csiusa.Architecture.Tests;

// ADR-0009: how a module's Core/Domain/ is organized. One folder per aggregate, named in the plural, holding
// everything that aggregate owns; Booking.Core/Domain/Bookings/ is the worked example.
//   Booking.Core/Domain/
//   ├── Bookings/                  one aggregate: Booking
//   │   ├── Booking.cs             aggregate root: state, behaviour, invariants
//   │   ├── BookingErrors.cs       every expected failure of the aggregate, with stable codes
//   │   ├── IBookingRepository.cs  persistence port, implemented in Infra/DAL
//   │   └── Rules/                 one class per invariant
//   ├── <Aggregates>/              the next aggregate, same shape
//   ├── Policies/                  pure decisions over several aggregates (none yet)
//   └── I<Role>Context.cs          who is acting, as the domain sees it (none yet)
// - Base types come from BuildingBlocks/DomainModel: the root of each aggregate folder derives from AggregateRoot and
//   nothing else does (only a root has a repository); child entities from Entity (equal when type and Id match);
//   values with no identity from ValueObject, listing their equality components. None of them carries domain events.
// - The folder is the aggregate boundary: child entities, value objects and enumerations sit beside the root, and
//   only the root's methods change them.
// - Constructors are private. An aggregate is created by a static factory on itself (Booking.Confirm), or on the
//   aggregate that guards the invariant, through an internal factory. A value object has a static factory
//   returning ErrorOr<T>.
// - Every invariant is one internal sealed record in Rules/, named for what must hold and ending in Rule. Its fields
//   are the values it checks; it reads nothing else. Its Error is a field of the aggregate's <Aggregate>Errors class.
//   A root method checks its rules first with BusinessRule.Check(...), returns rules.Errors if any is broken, and
//   only then changes state.
// - Time comes in as a value: a rule that needs the current time takes Now, which the handler gets from an injected
//   IDateTimeProvider (clock.UtcNow) and passes into the domain.
// - No domain events, no Events/ folder (ADR-0004).
public sealed class DomainStructureTests
{
    // "One folder per aggregate, named in the plural: the root's name plus s (Bookings/Booking.cs)." Only
    // Policies/ and interfaces such as the current user sit elsewhere in Domain/.
    [Fact]
    public void Domain_types_sit_in_a_folder_per_aggregate_or_Policies()
    {
        var misplaced = Codebase.Modules.SelectMany(module => module.CoreTypes
            .Where(type => type.IsInDomain(module))
            .Where(type => !FitsTheLayout(type, module))
            .Select(type => type.FullName));

        Assert.Empty(misplaced);
    }

    // "The root of each aggregate folder derives from AggregateRoot; child entities from Entity." Only roots
    // are aggregate roots, so only they get a repository.
    [Fact]
    public void Aggregate_roots_are_exactly_the_roots_of_the_aggregate_folders()
    {
        var roots = Codebase.Modules.SelectMany(module => module.CoreTypes
                .Where(type => type.IsInDomain(module) && type.Namespace!.EndsWith($".{type.Name}s", StringComparison.Ordinal)))
            .ToList();
        var aggregateRoots = Codebase.Modules.SelectMany(module => module.CoreTypes)
            .Where(type => type.IsSubclassOf(typeof(AggregateRoot)))
            .ToList();

        Assert.NotEmpty(roots);
        Assert.Equal(roots.Select(type => type.FullName).Order(StringComparer.Ordinal),
            aggregateRoots.Select(type => type.FullName).Order(StringComparer.Ordinal));
    }

    // "Rules/: one internal sealed record per invariant, named for what must hold (...Rule)."
    [Fact]
    public void Business_rules_are_internal_sealed_records_named_Rule_in_their_aggregate_s_Rules_folder()
    {
        var rules = Codebase.Modules.SelectMany(module => module.CoreTypes.Select(type => (module, type)))
            .Where(found => typeof(IBusinessRule).IsAssignableFrom(found.type) || found.type.Namespace?.EndsWith(".Rules", StringComparison.Ordinal) == true)
            .ToList();

        var wrong = rules
            .Where(found => !typeof(IBusinessRule).IsAssignableFrom(found.type)
                || !found.type.IsInDomain(found.module)
                || found.type.Namespace?.EndsWith(".Rules", StringComparison.Ordinal) != true
                || found.type.IsPublic
                || !found.type.IsSealed
                || !found.type.IsRecord()
                || !found.type.Name.EndsWith("Rule", StringComparison.Ordinal))
            .Select(found => found.type.FullName);

        Assert.NotEmpty(rules);
        Assert.Empty(wrong);
    }

    // "A rule's Error is a field of its aggregate's <Aggregate>Errors class, so every code stays in one catalog."
    [Fact]
    public void A_rule_s_error_is_a_field_of_its_aggregate_s_Errors_class()
    {
        var wrong = Codebase.Modules.SelectMany(module => module.CoreTypes)
            .Where(type => typeof(IBusinessRule).IsAssignableFrom(type) && !type.IsAbstract)
            .Where(rule => !ErrorsOfItsAggregate(rule).Contains(ErrorOf(rule)))
            .Select(rule => $"{rule.FullName}: {ErrorOf(rule).Code}");

        Assert.Empty(wrong);
    }

    // "No domain events (ADR-0004)": no Events/ folder in a module, and no type in Core named ...Event.
    [Fact]
    public void Modules_have_no_domain_events()
    {
        var folders = Directory.EnumerateDirectories(Path.Combine(Codebase.Src, "Modules"), "Events", SearchOption.AllDirectories)
            .Where(folder => !Codebase.IsBuildOutput(folder))
            .Select(Codebase.RelativePath);
        var types = Codebase.Modules.SelectMany(module => module.CoreTypes)
            .Where(type => type.Name.EndsWith("Event", StringComparison.Ordinal) || type.Name.EndsWith("Events", StringComparison.Ordinal))
            .Select(type => type.FullName!);

        Assert.Empty(folders.Concat(types));
    }

    // "Time comes in as a value": handlers take IDateTimeProvider and pass its value into the domain. No module's
    // Core reads the system clock or TimeProvider itself.
    [Fact]
    public void Core_never_reads_the_clock_itself()
    {
        // Whole words: IDateTimeProvider is the allowed way in, and it contains "TimeProvider".
        string[] clockReads = [@"\bDateTime\.(UtcNow|Now|Today)\b", @"\bDateTimeOffset\.(UtcNow|Now)\b", @"\bTimeProvider\b"];
        var readers = Codebase.Modules
            .SelectMany(module => Codebase.SourceFiles(Path.Combine(Codebase.Src, "Modules", module.Name, $"{module.Name}.Core")))
            .SelectMany(file => clockReads
                .Where(read => Regex.IsMatch(File.ReadAllText(file), read))
                .Select(read => $"{Codebase.RelativePath(file)}: {read}"));

        Assert.Empty(readers);
    }

    private static bool FitsTheLayout(Type type, AppModule module)
    {
        var domain = $"{module.CoreNamespace}.Domain";
        var below = type.Namespace == domain ? [] : type.Namespace![(domain.Length + 1)..].Split('.');
        return below switch
        {
            [] => type.IsInterface,
            ["Policies"] => true,
            [var folder] => HasRoot(folder),
            [var folder, "Rules"] => HasRoot(folder),
            _ => false,
        };

        bool HasRoot(string folder) => module.Core.GetType($"{domain}.{folder}.{folder[..^1]}") is not null;
    }

    // Rules read only their own fields to pick the error, so an uninitialized instance is enough.
    private static Error ErrorOf(Type rule) => ((IBusinessRule)RuntimeHelpers.GetUninitializedObject(rule)).Error;

    private static IEnumerable<Error> ErrorsOfItsAggregate(Type rule)
    {
        var folder = rule.Namespace![..^".Rules".Length];
        var aggregate = folder[(folder.LastIndexOf('.') + 1)..^1];
        return rule.Assembly.GetType($"{folder}.{aggregate}Errors")?
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.FieldType == typeof(Error))
            .Select(field => (Error)field.GetValue(null)!)
            ?? [];
    }
}
