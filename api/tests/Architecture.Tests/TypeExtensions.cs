using System.Reflection;
using ErrorOr;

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
