using System.Reflection;
using System.Text.RegularExpressions;
using ErrorOr;
using FluentValidation;

namespace Csiusa.Architecture.Tests;

public static class TypeExtensions
{
    public static bool IsStaticClass(this Type type) => type is { IsClass: true, IsAbstract: true, IsSealed: true };

    // The compiler gives every record class a <Clone>$ method.
    public static bool IsRecord(this Type type) => type.GetMethod("<Clone>$") is not null;

    // Wolverine finds handlers by name: a class whose name ends in Handler or Consumer.
    public static bool IsHandler(this Type type) =>
        type.Name.EndsWith("Handler", StringComparison.Ordinal) || type.Name.EndsWith("Consumer", StringComparison.Ordinal);

    public static bool IsIntegrationEvent(this Type type) => type.Assembly == Codebase.IntegrationEvents;

    public static bool IsErrorOr(this Type type) => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ErrorOr<>);

    // The IValidator<TCommand> interfaces a FluentValidation validator implements, one per command it validates.
    public static IEnumerable<Type> ValidatorInterfaces(this Type type) => type is { IsClass: true, IsAbstract: false }
        ? type.GetInterfaces().Where(face => face.IsGenericType && face.GetGenericTypeDefinition() == typeof(IValidator<>))
        : [];

    // Folders named for a technical layer or a kind of type, never for a feature. Rules/ is allowed inside a feature only.
    private static readonly string[] LayerFolders =
        ["Domain", "Application", "Infrastructure", "Commands", "Queries", "Handlers", "Validators", "Entities",
            "ValueObjects", "Rules", "Policies", "Repositories", "Interfaces", "Events"];

    // Directly in a folder at the root of Core that is named for a feature (Booking.Core/Bookings/).
    public static bool IsInAFeatureFolder(this Type type, AppModule module) =>
        type.Namespace is { } folder && IsAFeatureFolder(folder, module);

    // In the one folder a feature may have inside it, for its business rules (Booking.Core/Bookings/Rules/).
    public static bool IsInARulesFolder(this Type type, AppModule module) =>
        type.Namespace is { } folder
        && folder.EndsWith(RulesFolder, StringComparison.Ordinal)
        && IsAFeatureFolder(folder[..^RulesFolder.Length], module);

    // The namespace of the aggregate a business rule belongs to: the feature folder around its Rules/.
    public static string FeatureOfRule(this Type rule) => rule.Namespace![..^RulesFolder.Length];

    // Declared in <fileName>.cs in the type's own folder at the root of Core.
    public static bool IsDeclaredIn(this Type type, AppModule module, string fileName)
    {
        var file = Path.Combine(Codebase.Src, "Modules", module.Name, $"{module.Name}.Core",
            type.Namespace!.Split('.')[^1], $"{fileName}.cs");
        return File.Exists(file)
            && Regex.IsMatch(File.ReadAllText(file), $@"^public .*\b(class|record) {type.Name}\b", RegexOptions.Multiline);
    }

    private const string RulesFolder = ".Rules";

    private static bool IsAFeatureFolder(string folder, AppModule module) =>
        folder.StartsWith($"{module.CoreNamespace}.", StringComparison.Ordinal)
        && folder[(module.CoreNamespace.Length + 1)..] is var feature
        && !feature.Contains('.', StringComparison.Ordinal)
        && !LayerFolders.Contains(feature, StringComparer.OrdinalIgnoreCase);

    public static bool IsFromAModuleCore(this Type type) =>
        type.Assembly.GetName().Name is { } name
        && name.StartsWith("Csiusa.", StringComparison.Ordinal)
        && name.EndsWith(".Core", StringComparison.Ordinal);

    // The types of a type's public properties, and the types they are built from (generic arguments, array elements).
    public static IEnumerable<Type> PropertyTypes(this Type type) => type
        .GetProperties(BindingFlags.Public | BindingFlags.Instance)
        .SelectMany(property => Unfold(property.PropertyType));

    private static IEnumerable<Type> Unfold(Type type)
    {
        Type[] parts = type.HasElementType ? [type.GetElementType()!] : type.GetGenericArguments();
        return parts.SelectMany(Unfold).Prepend(type);
    }
}
