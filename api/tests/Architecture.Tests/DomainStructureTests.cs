using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Csiusa.DomainModel;
using ErrorOr;

namespace Csiusa.Architecture.Tests;

// ADR-0009: how a module's domain model is organized. An aggregate lives in the feature folder named after it in the
// plural, in Core beside the use cases that change it (CoreTests), or in Domain once Core is split;
// Booking.Domain/Bookings/ is the worked example.
// The folder holds the aggregate root (state, behaviour, invariants), <Aggregate>Errors (every expected failure, with
// stable codes), I<Aggregate>Repository (implemented in Infra/DAL) and Rules/ (one class per invariant, named
// <Aggregate>...Rule).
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
    // "An aggregate lives in the feature folder named after it in the plural": the root's name plus s
    // (Bookings/Booking.cs). It derives from AggregateRoot, child entities from Entity: only roots get a repository.
    [Fact]
    public void Aggregate_roots_are_exactly_the_types_their_feature_folder_is_named_after()
    {
        var roots = Codebase.Modules.SelectMany(module => module.CoreTypes
                .Where(type => type.IsInAFeatureFolder(module) && type.Namespace!.EndsWith($".{type.Name}s", StringComparison.Ordinal)))
            .ToList();
        var aggregateRoots = Codebase.Modules.SelectMany(module => module.CoreTypes)
            .Where(type => type.IsSubclassOf(typeof(AggregateRoot)))
            .ToList();

        Assert.NotEmpty(roots);
        Assert.Equal(roots.Select(type => type.FullName).Order(StringComparer.Ordinal),
            aggregateRoots.Select(type => type.FullName).Order(StringComparer.Ordinal));
    }

    // Splitting Core puts the domain model in Domain, and Application holds use cases only.
    [Fact]
    public void The_Application_of_a_split_module_holds_no_part_of_the_domain_model()
    {
        var misplaced = Codebase.Modules.Where(module => module.IsSplit)
            .SelectMany(module => Codebase.TypesOf(module.Application))
            .Where(type => type.IsSubclassOf(typeof(Entity))
                || type.IsSubclassOf(typeof(ValueObject))
                || typeof(IBusinessRule).IsAssignableFrom(type)
                || type.Name.EndsWith("Errors", StringComparison.Ordinal)
                || type.Name.EndsWith("Repository", StringComparison.Ordinal))
            .Select(type => type.FullName);

        Assert.Empty(misplaced);
    }

    // "One internal sealed record per invariant, in Rules/, named for what must hold (...Rule)."
    [Fact]
    public void Business_rules_are_internal_sealed_records_named_Rule_in_their_aggregate_s_Rules_folder()
    {
        var rules = Codebase.Modules.SelectMany(module => module.CoreTypes.Select(type => (module, type)))
            .Where(found => typeof(IBusinessRule).IsAssignableFrom(found.type) || found.type.Name.EndsWith("Rule", StringComparison.Ordinal))
            .ToList();

        var wrong = rules
            .Where(found => !typeof(IBusinessRule).IsAssignableFrom(found.type)
                || !found.type.IsInARulesFolder(found.module)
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
            .SelectMany(module => module.CoreProjects.SelectMany(project =>
                Codebase.SourceFiles(Path.Combine(Codebase.Src, "Modules", module.Name, project))))
            .SelectMany(file => clockReads
                .Where(read => Regex.IsMatch(File.ReadAllText(file), read))
                .Select(read => $"{Codebase.RelativePath(file)}: {read}"));

        Assert.Empty(readers);
    }

    // Rules read only their own fields to pick the error, so an uninitialized instance is enough.
    private static Error ErrorOf(Type rule) => ((IBusinessRule)RuntimeHelpers.GetUninitializedObject(rule)).Error;

    private static IEnumerable<Error> ErrorsOfItsAggregate(Type rule)
    {
        var folder = rule.FeatureOfRule();
        var aggregate = folder[(folder.LastIndexOf('.') + 1)..^1];
        return rule.Assembly.GetType($"{folder}.{aggregate}Errors")?
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(field => field.FieldType == typeof(Error))
            .Select(field => (Error)field.GetValue(null)!)
            ?? [];
    }
}
