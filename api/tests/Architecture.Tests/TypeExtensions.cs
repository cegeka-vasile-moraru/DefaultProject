using System.Reflection;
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

    // Domain/ or a folder below it (Domain/Bookings/, Domain/Bookings/Rules/).
    public static bool IsInDomain(this Type type, AppModule module) =>
        type.Namespace == $"{module.CoreNamespace}.Domain"
        || type.Namespace?.StartsWith($"{module.CoreNamespace}.Domain.", StringComparison.Ordinal) == true;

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
