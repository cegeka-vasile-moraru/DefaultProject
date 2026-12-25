using System.Reflection;

namespace Csiusa.Architecture.Tests;

// One module (a folder under api/src/Modules) and its projects, compiled: Core, Infra, and Contracts if it has one.
public sealed class AppModule(string name)
{
    public string Name { get; } = name;

    public Assembly Core => Codebase.Load($"{Name}.Core");

    public Assembly Infra => Codebase.Load($"{Name}.Infra");

    // Null until another module needs to call this one (ADR-0008).
    public Assembly? Contracts => Codebase.Projects.Any(project => project.Name == $"{Name}.Contracts")
        ? Codebase.Load($"{Name}.Contracts")
        : null;

    public IReadOnlyList<Type> CoreTypes => Codebase.TypesOf(Core);

    public IReadOnlyList<Type> InfraTypes => Codebase.TypesOf(Infra);

    public IReadOnlyList<Type> ContractsTypes => Contracts is null ? [] : Codebase.TypesOf(Contracts);

    public IEnumerable<Type> Types => CoreTypes.Concat(InfraTypes).Concat(ContractsTypes);

    public string CoreNamespace => $"Csiusa.{Name}.Core";

    public string InfraNamespace => $"Csiusa.{Name}.Infra";

    public override string ToString() => Name;
}
