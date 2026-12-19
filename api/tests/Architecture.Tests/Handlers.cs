using System.Reflection;
using System.Runtime.CompilerServices;

namespace Csiusa.Architecture.Tests;

// Wolverine handlers: classes named ...Handler or ...Consumer, with Handle methods.
public static class Handlers
{
    public static IEnumerable<(AppModule Module, MethodInfo Handle)> HandleMethods => Codebase.Modules
        .SelectMany(module => module.Types
            .Where(type => type.IsHandler())
            .SelectMany(type => type.GetMethods(
                BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            .Where(method => method.Name == "Handle")
            .Select(handle => (module, handle)));

    // The first parameter is the message the handler handles.
    public static Type MessageOf(MethodInfo handle) => handle.GetParameters()[0].ParameterType;

    // What a handler returns, out of its Task or ValueTask, split into tuple items, with each item's nullability.
    public static IReadOnlyList<NullabilityInfo> ResultItems(MethodInfo handle)
    {
        var result = new NullabilityInfoContext().Create(handle.ReturnParameter);
        if (result.Type.IsGenericType
            && (result.Type.GetGenericTypeDefinition() == typeof(Task<>)
                || result.Type.GetGenericTypeDefinition() == typeof(ValueTask<>)))
        {
            result = result.GenericTypeArguments[0];
        }

        return result.Type.IsValueType && typeof(ITuple).IsAssignableFrom(result.Type)
            ? result.GenericTypeArguments
            : [result];
    }

    public static string Describe(MethodInfo handle) => $"{handle.DeclaringType!.FullName}.Handle({MessageOf(handle).Name})";
}
