using System.Reflection;

namespace Csiusa.Architecture.Tests;

// One module (a folder under api/src/Modules) and its projects, compiled: Core, or Domain and Application once Core is
// split (ADR-0008); Infra; and Contracts if it has one. "Core" in these tests is both halves of a split one.
public sealed class AppModule(string name)
{
    public string Name { get; } = name;

    public bool IsSplit => Codebase.Projects.Any(project => project.Name == $"{Name}.Domain");

    // The projects Core consists of, by name.
    public IReadOnlyList<string> CoreProjects => IsSplit ? [ApplicationProject, DomainProject] : [$"{Name}.Core"];

    public string DomainProject => IsSplit ? $"{Name}.Domain" : $"{Name}.Core";

    public string ApplicationProject => IsSplit ? $"{Name}.Application" : $"{Name}.Core";

    // Aggregates, business rules, errors and repository interfaces.
    public Assembly Domain => Codebase.Load(DomainProject);

    // Use cases, and the class that registers them.
    public Assembly Application => Codebase.Load(ApplicationProject);

    public IEnumerable<Assembly> CoreAssemblies => CoreProjects.Select(Codebase.Load);

    public Assembly Infra => Codebase.Load($"{Name}.Infra");

    // Null until another module needs to call this one (ADR-0008).
    public Assembly? Contracts => Codebase.Projects.Any(project => project.Name == $"{Name}.Contracts")
        ? Codebase.Load($"{Name}.Contracts")
        : null;

    public IReadOnlyList<Type> CoreTypes => [.. CoreAssemblies.SelectMany(Codebase.TypesOf)];

    public IReadOnlyList<Type> InfraTypes => Codebase.TypesOf(Infra);

    public IReadOnlyList<Type> ContractsTypes => Contracts is null ? [] : Codebase.TypesOf(Contracts);

    public IEnumerable<Type> Types => CoreTypes.Concat(InfraTypes).Concat(ContractsTypes);

    public IEnumerable<string> CoreNamespaces => CoreProjects.Select(project => $"Csiusa.{project}");

    // BookingApplication, OperationsCore: registers the project's services, in Add<Module>Application or Add<Module>Core.
    public string RegistrationClass => ApplicationProject.Replace(".", "", StringComparison.Ordinal);

    public string RegistrationClassFullName => $"Csiusa.{ApplicationProject}.{RegistrationClass}";

    public string InfraNamespace => $"Csiusa.{Name}.Infra";

    public override string ToString() => Name;
}
