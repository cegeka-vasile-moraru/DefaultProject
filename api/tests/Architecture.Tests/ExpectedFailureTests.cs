using System.Reflection;
using System.Text.RegularExpressions;
using Csiusa.DomainModel;
using ErrorOr;
using Wolverine;
using Wolverine.Runtime.Handlers;

namespace Csiusa.Architecture.Tests;

// ADR-0005, expected failures and mapping. ErrorOr and FluentValidation are the only packages Core may use besides
// Wolverine. Rules no test here can see:
// - A command handler checks for errors before adding anything to a repository: Wolverine calls SaveChanges
//   whenever the handler returns, error or not.
// - Only InvokeAsync<T> with the exact result type receives the result. Sent any other way (SendAsync,
//   PublishAsync, a durable queue, cascaded from another handler, or invoked with a different T), the ErrorOr is
//   published as an ordinary message nobody handles, and an expected failure vanishes with no log, no retry and no
//   dead letter. A command that runs asynchronously throws on failure instead, like an integration event handler.
// - Endpoints turn errors into HTTP with errors.ToProblem() (BuildingBlocks/Http), and never build an error body by
//   hand: every error response is a ProblemDetails (RFC 9457), set up once in the host's AddHttp (HttpHosting.cs).
// - Mappers sit in Infra/Api, not in Contracts/, because a future Contracts project may not reference Core
//   (ADR-0008). Mapperly stays in Infra: Core builds its integration events by hand.
public sealed partial class ExpectedFailureTests
{
    // "Its errors are static fields of one <Aggregate>Errors class beside the aggregate root in its feature folder
    // (BookingErrors.TimeSlotEndsBeforeStart)."
    [Fact]
    public void Errors_are_static_readonly_fields_of_an_Aggregate_Errors_class_beside_its_root()
    {
        var misplaced = Codebase.Modules.SelectMany(module => module.Types
            .SelectMany(type => type.GetFields(
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly))
            .Where(field => field.FieldType == typeof(Error))
            .Where(field => !field.IsPublic || !field.IsInitOnly || !IsErrorsClass(field.DeclaringType!, module))
            .Select(field => $"{field.DeclaringType!.FullName}.{field.Name}"));

        Assert.Empty(misplaced);
    }

    // "with a stable code such as Booking.TimeSlot.EndsBeforeStart": clients match on it, and a validation
    // problem is keyed by it.
    [Fact]
    public void Error_codes_start_with_their_aggregate_and_are_unique()
    {
        var errors = Codebase.Modules
            .SelectMany(module => module.CoreTypes.Where(type => IsErrorsClass(type, module)))
            .SelectMany(errorsClass => errorsClass.GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(field => field.FieldType == typeof(Error))
                .Select(field => (Aggregate: AggregateOf(errorsClass), Field: $"{errorsClass.Name}.{field.Name}",
                    ((Error)field.GetValue(null)!).Code)))
            .ToList();

        var unprefixed = errors
            .Where(error => !error.Code.StartsWith($"{error.Aggregate}.", StringComparison.Ordinal))
            .Select(error => $"{error.Field}: {error.Code}");
        var duplicated = errors.GroupBy(error => error.Code, StringComparer.Ordinal)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key);

        Assert.NotEmpty(errors);
        Assert.Empty(unprefixed);
        Assert.Empty(duplicated);
    }

    // "A command handler an endpoint invokes returns a tuple: the ErrorOr result first, then any integration
    // event, null on failure." Every published event is named in the signature; OutgoingMessages stands in
    // when the number or types of events vary.
    [Fact]
    public void A_handler_returning_ErrorOr_returns_it_first_then_only_nullable_integration_events()
    {
        var returningErrorOr = Handlers.HandleMethods
            .Select(found => found.Handle)
            .Where(handle => Handlers.ResultItems(handle).Any(item => item.Type.IsErrorOr()))
            .ToList();

        var wrong = returningErrorOr
            .Where(handle => Handlers.ResultItems(handle) is var items
                && (!items[0].Type.IsErrorOr() || !items.Skip(1).All(IsPublishedEvent)))
            .Select(Handlers.Describe);

        Assert.NotEmpty(returningErrorOr);
        Assert.Empty(wrong);
    }

    // "Only InvokeAsync<T> with the exact result type receives the result." Any other T leaves the handler's
    // ErrorOr unmatched: Wolverine publishes it to nobody, and an expected failure vanishes.
    [Fact]
    public void InvokeAsync_asks_for_exactly_the_first_result_item_of_one_of_its_module_s_handlers()
    {
        var calls = Codebase.Modules.SelectMany(module => Codebase.SourceFiles(Path.Combine(Codebase.Src, "Modules", module.Name))
                .SelectMany(file => File.ReadLines(file)
                    .Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal))
                    .SelectMany(line => InvokeAsyncCall().Matches(line))
                    .Select(match => (module, File: Codebase.RelativePath(file), Asked: Regex.Replace(match.Groups["type"].Value, @"\s", "")))))
            .ToList();

        var unmatched = calls
            .Where(call => !Handlers.HandleMethods
                .Where(found => found.Module == call.module)
                .Any(found => CSharpName(Handlers.ResultItems(found.Handle)[0].Type) == call.Asked))
            .Select(call => $"{call.File}: InvokeAsync<{call.Asked}>");

        Assert.NotEmpty(calls);
        Assert.Empty(unmatched);
    }

    // "Integration event handlers keep throwing. Wolverine retries a handler that throws and then
    // dead-letters the message; a returned error would end the message silently." The retry policy sits
    // next to the handler, in a static Configure(HandlerChain chain).
    [Fact]
    public void An_integration_event_handler_returns_no_ErrorOr_and_configures_its_retries()
    {
        var eventHandlers = Handlers.HandleMethods
            .Select(found => found.Handle)
            .Where(handle => Handlers.MessageOf(handle).IsIntegrationEvent())
            .ToList();

        var wrong = eventHandlers
            .Where(handle => Handlers.ResultItems(handle).Any(item => item.Type.IsErrorOr())
                || !ConfiguresItsChain(handle.DeclaringType!))
            .Select(Handlers.Describe);

        Assert.NotEmpty(eventHandlers);
        Assert.Empty(wrong);
    }

    // "[Mapper] internal static partial class in Infra/Api/, not in Contracts/", named <Module>Mapper, or <Aggregate>Mapper
    // when a module has a mapper per feature. Mapperly's attributes are compiled away, so this reads the source.
    [Fact]
    public void Mappers_are_internal_static_partial_classes_in_Infra_Api_named_after_their_module_or_aggregate()
    {
        var mappers = MapperDeclarations().ToList();

        var wrong = mappers
            .Where(mapper => mapper.Folder != $"api/src/Modules/{mapper.Module}/{mapper.Module}.Infra/Api"
                || mapper.Modifiers != "internal static partial"
                || mapper.Name != $"{mapper.Module}Mapper"
                    && !Codebase.Module(mapper.Module).CoreTypes.Any(type =>
                        type.IsSubclassOf(typeof(AggregateRoot)) && mapper.Name == $"{type.Name}Mapper"))
            .Select(mapper => $"{mapper.Folder}: {mapper.Modifiers} class {mapper.Name}");

        Assert.NotEmpty(mappers);
        Assert.Empty(wrong);
    }

    // "Request → command methods use RequiredMappingStrategy.Source (every field the API accepts must be
    // used); domain → response methods use RequiredMappingStrategy.Target (every field the API promises
    // must be filled)."
    [Fact]
    public void A_mapper_uses_every_request_field_and_fills_every_response_field()
    {
        var methods = MapperDeclarations()
            .SelectMany(mapper =>
            {
                var declared = RequiredMapping().Matches(mapper.Source).ToDictionary(
                    match => $"{match.Groups["method"].Value}({match.Groups["from"].Value.Split('.')[^1]})",
                    match => match.Groups["strategy"].Value,
                    StringComparer.Ordinal);
                var type = Codebase.Module(mapper.Module).Infra.GetType($"Csiusa.{mapper.Module}.Infra.Api.{mapper.Name}")!;

                return type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)
                    .Select(method =>
                    {
                        var key = $"{method.Name}({method.GetParameters()[0].ParameterType.Name})";
                        return (Method: $"{type.Name}.{key}", Expected: ExpectedStrategy(method),
                            Actual: declared.GetValueOrDefault(key, "none"));
                    });
            })
            .ToList();

        var wrong = methods
            .Where(method => method.Actual != method.Expected)
            .Select(method => $"{method.Method}: RequiredMappingStrategy.{method.Actual}, expected {method.Expected}");

        Assert.NotEmpty(methods);
        Assert.Empty(wrong);
    }

    // A named item after the ErrorOr is either an integration event, null on failure, or OutgoingMessages.
    private static bool IsPublishedEvent(NullabilityInfo item) =>
        item.Type.IsIntegrationEvent() && item.ReadState == NullabilityState.Nullable
        || item.Type == typeof(OutgoingMessages);

    private static bool ConfiguresItsChain(Type handler) =>
        handler.GetMethod("Configure", BindingFlags.Public | BindingFlags.Static, [typeof(HandlerChain)])?.ReturnType
            == typeof(void);

    private static bool IsErrorsClass(Type type, AppModule module) =>
        type.IsStaticClass()
        && type.IsInAFeatureFolder(module)
        && type.Name.EndsWith("Errors", StringComparison.Ordinal)
        && module.Domain.GetType($"{type.Namespace}.{AggregateOf(type)}") is not null;

    // ErrorOr<Created>, not ErrorOr`1: the type as the source spells it.
    private static string CSharpName(Type type) => type.IsGenericType
        ? $"{type.Name[..type.Name.IndexOf('`', StringComparison.Ordinal)]}<{string.Join(',', type.GetGenericArguments().Select(CSharpName))}>"
        : type.Name;

    private static string AggregateOf(Type errorsClass) => errorsClass.Name[..^"Errors".Length];

    private static string ExpectedStrategy(MethodInfo method) =>
        (IsDto(method.GetParameters()[0].ParameterType), IsDto(method.ReturnType)) switch
        {
            (true, false) => "Source",
            (false, true) => "Target",
            _ => "a DTO on exactly one side",
        };

    private static bool IsDto(Type type) => type.Namespace?.EndsWith(".Infra.Contracts", StringComparison.Ordinal) == true;

    private static IEnumerable<(string Module, string Folder, string Modifiers, string Name, string Source)> MapperDeclarations() =>
        Codebase.SourceFiles(Path.Combine(Codebase.Src, "Modules"))
            .Select(file => (Folder: Codebase.RelativePath(Path.GetDirectoryName(file)!), Source: File.ReadAllText(file)))
            .SelectMany(file => MapperClass().Matches(file.Source).Select(match => (
                Module: file.Folder.Split('/')[3],
                file.Folder,
                Modifiers: string.Join(' ', match.Groups["modifiers"].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries)),
                match.Groups["name"].Value,
                file.Source)));

    [GeneratedRegex(@"\.InvokeAsync<(?<type>[^()]+)>\(")]
    private static partial Regex InvokeAsyncCall();

    [GeneratedRegex(@"\[Mapper(?:\([^)]*\))?\]\s*(?<modifiers>(?:\w+\s+)*?)class\s+(?<name>\w+)")]
    private static partial Regex MapperClass();

    [GeneratedRegex(@"\[MapperRequiredMapping\(RequiredMappingStrategy\.(?<strategy>\w+)\)\]\s*public\s+static\s+partial\s+[\w.<>?]+\s+(?<method>\w+)\(\s*(?:this\s+)?(?<from>[\w.<>?]+)\s")]
    private static partial Regex RequiredMapping();
}
