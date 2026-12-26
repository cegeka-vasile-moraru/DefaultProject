namespace Csiusa.Architecture.Tests;

// ADR-0008 and step 1 of adding a module (ModuleLayoutTests): which way dependencies point.
// The .csproj files say what a project may reference; the compiled assemblies show what its code
// actually uses, including types that arrive through another package.
public sealed class DependencyTests
{
    // "Core holds the business logic: no EF Core, no ASP.NET Core." Mapperly, BuildingBlocks/Http and
    // BuildingBlocks/Database stay in Infra.
    private static readonly string[] TechnicalAssemblies =
        ["Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore", "Npgsql", "Riok.Mapperly", "Csiusa.Http", "Csiusa.Database"];

    // "It may use Wolverine"; "ErrorOr and FluentValidation are the only packages Core may use besides Wolverine".
    private static readonly string[] CorePackages = ["WolverineFx", "ErrorOr", "FluentValidation"];

    public static TheoryData<string> Modules => Codebase.ModuleNames;

    [Theory]
    [MemberData(nameof(Modules))]
    public void Infra_references_its_own_Core(string module) =>
        Assert.Contains(Codebase.Module(module).ApplicationProject, Codebase.Project($"{module}.Infra").ProjectReferences);

    // "A Core that publishes or handles integration events references BuildingBlocks/IntegrationEvents"; a Core
    // with a domain model references BuildingBlocks/DomainModel; one that needs the time, BuildingBlocks/Time.
    private static readonly string[] CoreProjectReferences = ["DomainModel", "IntegrationEvents", "Time"];

    [Theory]
    [MemberData(nameof(Modules))]
    public void Core_references_no_project_but_DomainModel_IntegrationEvents_and_Time(string module) =>
        Assert.All(Codebase.Module(module).CoreProjects, project =>
            Assert.Empty(Codebase.Project(project).ProjectReferences
                .Except([.. CoreProjectReferences, .. DomainOfItsOwn(module, project)], StringComparer.Ordinal)));

    // The domain neither uses the use cases nor knows of messages, input validation or the clock.
    [Fact]
    public void The_Domain_of_a_split_module_references_nothing_but_DomainModel_and_ErrorOr()
    {
        var split = Codebase.Modules.Where(module => module.IsSplit).ToList();

        Assert.NotEmpty(split);
        Assert.All(split, module =>
        {
            var domain = Codebase.Project(module.DomainProject);
            Assert.Equal(["DomainModel"], domain.ProjectReferences);
            Assert.Equal(["ErrorOr"], domain.Packages);
        });
    }

    [Theory]
    [MemberData(nameof(Modules))]
    public void Core_references_no_package_but_Wolverine_ErrorOr_and_FluentValidation_and_no_ASP_NET_Core(string module)
    {
        Assert.All(Codebase.Module(module).CoreProjects.Select(Codebase.Project), core =>
        {
            Assert.Empty(core.Packages.Except(CorePackages, StringComparer.Ordinal));
            Assert.Empty(core.FrameworkReferences);
        });
    }

    [Theory]
    [MemberData(nameof(Modules))]
    public void Core_code_uses_no_EF_Core_ASP_NET_Core_Npgsql_Mapperly_Http_or_Database(string module)
    {
        var used = Codebase.Module(module).CoreAssemblies.SelectMany(assembly => assembly.GetReferencedAssemblies())
            .Select(assembly => assembly.Name ?? "")
            .Where(name => TechnicalAssemblies.Any(technical => name.StartsWith(technical, StringComparison.Ordinal)));

        Assert.Empty(used);
    }

    // Modules talk through integration events and each other's Contracts, which only an Infra may reference.
    [Fact]
    public void No_module_project_references_another_module_but_an_Infra_its_Contracts()
    {
        var crossings = Codebase.Modules.SelectMany(module =>
            module.CoreProjects.Append($"{module.Name}.Infra").SelectMany(project => Codebase.Project(project)
                .ProjectReferences
                .Where(reference => IsInAnotherModule(reference, module) && !IsContractsUsedByInfra(reference, project))
                .Select(reference => $"{project} -> {reference}")));

        Assert.Empty(crossings);
    }

    // Whoever references a Contracts project gets nothing else of its module.
    [Fact]
    public void Contracts_reference_nothing_and_only_their_own_Infra_implements_them()
    {
        var contracts = Codebase.Modules.Where(module => module.Contracts is not null).ToList();

        Assert.NotEmpty(contracts);
        Assert.All(contracts, module =>
        {
            var project = Codebase.Project($"{module.Name}.Contracts");
            Assert.Empty(project.ProjectReferences);
            Assert.Empty(project.Packages);
            Assert.Empty(project.FrameworkReferences);
            Assert.All(module.ContractsTypes, type => Assert.True(type.IsPublic && (type.IsInterface || type.IsRecord()),
                $"{type.FullName} is neither a public interface nor a public record"));
            Assert.All(module.ContractsTypes.Where(type => type.IsInterface), contract =>
                Assert.Equal([module], Codebase.Modules.Where(other => other.InfraTypes.Any(type => type.IsClass && contract.IsAssignableFrom(type)))));
        });
    }

    [Fact]
    public void No_module_s_code_uses_another_module_but_an_Infra_its_Contracts()
    {
        var crossings = Codebase.Modules.SelectMany(module =>
            module.CoreAssemblies.Append(module.Infra).SelectMany(assembly => assembly.GetReferencedAssemblies()
                .Where(reference => IsInAnotherModule(reference.Name ?? "", module)
                    && !IsContractsUsedByInfra(reference.Name ?? "", assembly.GetName().Name ?? ""))
                .Select(reference => $"{assembly.GetName().Name} -> {reference.Name}")));

        Assert.Empty(crossings);
    }

    // "The API host references only the Infra projects": every one of them, and no Core.
    [Fact]
    public void The_API_host_references_every_module_s_Infra_and_no_Core()
    {
        var moduleReferences = Codebase.Project("Api").ProjectReferences
            .Where(reference => Codebase.Modules.Any(module => reference.StartsWith($"{module.Name}.", StringComparison.Ordinal)))
            .Order(StringComparer.Ordinal);

        Assert.Equal(Codebase.Modules.Select(module => $"{module.Name}.Infra"), moduleReferences);
    }

    [Fact]
    public void The_API_host_s_code_uses_no_module_s_Core()
    {
        var cores = Codebase.Modules.SelectMany(module => module.CoreAssemblies).Select(core => core.GetName().Name);
        var used = Codebase.Host.GetReferencedAssemblies().Select(assembly => assembly.Name).Intersect(cores);

        Assert.Empty(used);
    }

    // "Only integration event records belong in this project": Wolverine gives them [MessageIdentity], nothing else is needed.
    [Fact]
    public void IntegrationEvents_references_nothing_but_Wolverine()
    {
        var project = Codebase.Project("IntegrationEvents");

        Assert.Empty(project.ProjectReferences);
        Assert.Equal("WolverineFx", Assert.Single(project.Packages));
        Assert.Empty(project.FrameworkReferences);
    }

    // ADR-0009: Entity, AggregateRoot, ValueObject, IBusinessRule and BusinessRule.Check, on ErrorOr and nothing else.
    [Fact]
    public void DomainModel_references_nothing_but_ErrorOr()
    {
        var project = Codebase.Project("DomainModel");

        Assert.Empty(project.ProjectReferences);
        Assert.Equal("ErrorOr", Assert.Single(project.Packages));
        Assert.Empty(project.FrameworkReferences);
    }

    // "Time comes in as a value" (DomainStructureTests): IDateTimeProvider over .NET's TimeProvider, with no package at all.
    [Fact]
    public void Time_references_nothing()
    {
        var project = Codebase.Project("Time");

        Assert.Empty(project.ProjectReferences);
        Assert.Empty(project.Packages);
        Assert.Empty(project.FrameworkReferences);
    }

    // The connection string and the startup migrations, for the modules that have a DbContext and for the host.
    [Fact]
    public void Database_references_nothing_but_EF_Core_and_ASP_NET_Core_and_only_the_host_and_Infra_projects_reference_it()
    {
        var project = Codebase.Project("Database");
        var referencing = Codebase.Projects
            .Where(other => other.ProjectReferences.Contains("Database"))
            .Select(other => other.Name);

        Assert.Empty(project.ProjectReferences);
        Assert.Equal("Microsoft.EntityFrameworkCore.Relational", Assert.Single(project.Packages));
        Assert.Equal("Microsoft.AspNetCore.App", Assert.Single(project.FrameworkReferences));
        Assert.All(referencing, name => Assert.True(name == "Api" || name.EndsWith(".Infra", StringComparison.Ordinal), name));
    }

    // "Validating commands": BuildingBlocks/Validation is Wolverine middleware turning FluentValidation failures
    // into ErrorOr errors, and only the host references it.
    [Fact]
    public void Validation_references_nothing_but_Wolverine_FluentValidation_and_ErrorOr_and_only_the_host_references_it()
    {
        var project = Codebase.Project("Validation");
        var referencing = Codebase.Projects
            .Where(other => other.ProjectReferences.Contains("Validation"))
            .Select(other => other.Name);

        Assert.Empty(project.ProjectReferences);
        Assert.Equal(["ErrorOr", "FluentValidation", "WolverineFx"], project.Packages.Order(StringComparer.Ordinal));
        Assert.Empty(project.FrameworkReferences);
        Assert.Equal(["Api"], referencing);
    }

    // "Riok.Mapperly (with ExcludeAssets="runtime" PrivateAssets="all")": a source generator, absent at run
    // time and never passed on. "Mapperly stays in Infra."
    [Fact]
    public void Mapperly_is_a_build_time_only_package_of_module_Infra_projects()
    {
        var misused = Codebase.Projects.SelectMany(project => project.PackageReferences
            .Where(reference => (string?)reference.Attribute("Include") == "Riok.Mapperly")
            .Where(reference => !project.Name.EndsWith(".Infra", StringComparison.Ordinal)
                || ProjectFile.Setting(reference, "ExcludeAssets") != "runtime"
                || ProjectFile.Setting(reference, "PrivateAssets") != "all")
            .Select(_ => project.Name));

        Assert.Empty(misused);
    }

    private static IEnumerable<string> DomainOfItsOwn(string module, string project) =>
        Codebase.Module(module) is { IsSplit: true } split && project == split.ApplicationProject ? [split.DomainProject] : [];

    private static bool IsContractsUsedByInfra(string reference, string user) =>
        reference.EndsWith(".Contracts", StringComparison.Ordinal) && user.EndsWith(".Infra", StringComparison.Ordinal);

    // Projects are named <Module>.<Part>; their assemblies Csiusa.<Module>.<Part>.
    private static bool IsInAnotherModule(string name, AppModule module) =>
        Codebase.Modules.Any(other => other.Name != module.Name
            && (name.StartsWith($"{other.Name}.", StringComparison.Ordinal)
                || name.StartsWith($"Csiusa.{other.Name}.", StringComparison.Ordinal)));
}
