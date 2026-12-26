using System.Xml.Linq;

namespace Csiusa.Architecture.Tests;

// ADR-0008: what a module is, and where its projects sit in the repo and in the solution. The README's
// "Inside a module" draws the folders. Adding a module, in order (DependencyTests, ModuleEntryPointTests,
// TestProjectTests and C4Tests check the steps). A module another one calls synchronously also has <Module>.Contracts,
// with the interfaces its Infra implements (Identity.Contracts):
//   1. Create api/src/Modules/<Module>/<Module>.Core and <Module>.Infra, Infra referencing Core. A Core that
//      publishes or handles integration events references BuildingBlocks/IntegrationEvents; one with a domain model
//      (aggregates, business rules) BuildingBlocks/DomainModel; one that needs the current time BuildingBlocks/Time.
//      A Core whose use cases can fail references ErrorOr; its Infra then references BuildingBlocks/Http for
//      ToProblem(), and Riok.Mapperly (ExcludeAssets="runtime" PrivateAssets="all") once it has DTOs to map. A Core
//      with command validators references FluentValidation. CoreTests check its folders.
//   2. Add <Module>Module.cs to Infra with Add<Module>Module and Map<Module>Module. Each project registers its own
//      services in one method, and Add<Module>Module only calls those: Core's Add<Module>Core, in
//      <Module>Core.cs once it has a handler (ConfigureWolverine with opts.Discovery.IncludeAssembly,
//      and each command's validator); then Infra's Add<Module>Infra, in <Module>Infra.cs once it has a service of its
//      own (adapters, and Add<Module>Database). Add<Module>Database, in DAL/<Module>Database.cs, comes with the first
//      DbContext (the DbContext, its health check, AddMigration<TContext> from BuildingBlocks/Database, the
//      repositories). Once it has endpoints, add Api/<Module>.http beside them, with a request for each.
//   3. Reference the Infra project from api/src/Api. In Program.cs, call Add<Module>Module between AddApi and
//      AddMessaging, and Map<Module>Module.
//   4. Add both projects to Csiusa.slnx under 2. Modules/<Module>/.
//   5. Once its Core has logic of its own, add api/tests/<Module>.Tests to Csiusa.slnx under 4. Tests.
//   6. Add the module to the README's diagrams: the component diagram as "<Module> module", and the module diagram.
// Splitting a Core that outgrew one project (CoreTests say when): <Module>.Domain takes the aggregates, rules, errors and
// repository interfaces and references only DomainModel and ErrorOr; <Module>.Application takes the rest, with
// Add<Module>Application in <Module>Application.cs. Infra references Application, and Application references Domain.
public sealed class ModuleLayoutTests
{
    public static TheoryData<string> Modules => Codebase.ModuleNames;

    // Every module has a Core (or a Domain and an Application) and an Infra, and a Contracts once another module calls it.
    [Theory]
    [MemberData(nameof(Modules))]
    public void A_module_is_a_folder_with_a_Core_or_its_two_halves_an_Infra_and_at_most_a_Contracts_project(string module)
    {
        var expected = Codebase.Module(module).CoreProjects
            .Append($"{module}.Infra")
            .Select(project => $"api/src/Modules/{module}/{project}/{project}.csproj");
        var projects = Codebase.Projects
            .Select(project => project.RelativePath)
            .Where(path => path.StartsWith($"api/src/Modules/{module}/", StringComparison.Ordinal))
            .Where(path => path != $"api/src/Modules/{module}/{module}.Contracts/{module}.Contracts.csproj")
            .Order(StringComparer.Ordinal);

        Assert.Equal(expected, projects);
    }

    // "Add both projects to Csiusa.slnx under 2. Modules/<Module>/."
    [Fact]
    public void Every_API_project_is_in_the_solution_folder_for_its_kind()
    {
        var solution = XDocument.Load(Path.Combine(Codebase.Root, "Csiusa.slnx"));
        var folderOf = solution.Descendants("Project").ToDictionary(
            project => (string?)project.Attribute("Path") ?? "",
            project => (string?)project.Parent?.Attribute("Name"),
            StringComparer.Ordinal);

        var misplaced = Codebase.Projects
            .Select(project => (project.RelativePath, Expected: SolutionFolderFor(project.RelativePath),
                Actual: folderOf.GetValueOrDefault(project.RelativePath)))
            .Where(project => project.Actual != project.Expected)
            .Select(project =>
                $"{project.RelativePath}: in {project.Actual ?? "no folder (not in Csiusa.slnx)"}, expected {project.Expected}");

        Assert.Empty(misplaced);
    }

    private static string SolutionFolderFor(string projectPath) => projectPath.Split('/') switch
    {
        ["api", "src", "BuildingBlocks", ..] => "/1. BuildingBlocks/",
        ["api", "src", "Modules", var module, ..] => $"/2. Modules/{module}/",
        ["api", "src", "Api", ..] => "/3. Hosts/",
        ["api", "tests", ..] => "/4. Tests/",
        _ => "a folder this test does not know yet",
    };
}
