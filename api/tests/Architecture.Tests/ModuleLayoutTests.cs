using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Csiusa.Architecture.Tests;

// module-structure.md, "Today: Core + Infra" and "Adding a module": what a module is, and where its
// projects sit in the repo and in the solution.
public sealed partial class ModuleLayoutTests
{
    public static TheoryData<string> Modules => Codebase.ModuleNames;

    // "Every module has exactly two projects."
    [Theory]
    [MemberData(nameof(Modules))]
    public void A_module_is_a_folder_with_exactly_a_Core_and_an_Infra_project(string module)
    {
        string[] expected =
        [
            $"api/src/Modules/{module}/{module}.Core/{module}.Core.csproj",
            $"api/src/Modules/{module}/{module}.Infra/{module}.Infra.csproj",
        ];
        var projects = Codebase.Projects
            .Select(project => project.RelativePath)
            .Where(path => path.StartsWith($"api/src/Modules/{module}/", StringComparison.Ordinal))
            .Order(StringComparer.Ordinal);

        Assert.Equal(expected, projects);
    }

    // The table of modules and what each owns is the architecture's map; it must name every module.
    [Fact]
    public void The_module_table_in_the_architecture_doc_lists_exactly_the_module_folders()
    {
        var doc = File.ReadAllText(Path.Combine(Codebase.Root, "docs", "architecture", "module-structure.md"));
        var documented = ModuleTableRow().Matches(doc)
            .Select(row => row.Groups["module"].Value)
            .Order(StringComparer.Ordinal);

        Assert.Equal(Codebase.Modules.Select(module => module.Name), documented);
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

    [GeneratedRegex(@"^\|\s*\*\*(?<module>\w+)\*\*\s*\|", RegexOptions.Multiline)]
    private static partial Regex ModuleTableRow();
}
