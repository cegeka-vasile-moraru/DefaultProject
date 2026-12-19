using System.Reflection;

namespace Csiusa.Architecture.Tests;

// One module (a folder under api/src/Modules) and its two projects, compiled.
public sealed class AppModule(string name)
{
    public string Name { get; } = name;

    public Assembly Core => Codebase.Load($"{Name}.Core");

    public Assembly Infra => Codebase.Load($"{Name}.Infra");

    public IReadOnlyList<Type> CoreTypes => Codebase.TypesOf(Core);

    public IReadOnlyList<Type> InfraTypes => Codebase.TypesOf(Infra);

    public IEnumerable<Type> Types => CoreTypes.Concat(InfraTypes);

    public string CoreNamespace => $"Csiusa.{Name}.Core";

    public string InfraNamespace => $"Csiusa.{Name}.Infra";

    public override string ToString() => Name;
}
