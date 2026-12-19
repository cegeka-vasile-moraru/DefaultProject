using System.Text.RegularExpressions;

namespace Csiusa.Architecture.Tests;

// module-structure.md, "Tests".
public sealed partial class TestProjectTests
{
    private static readonly string Tests = Path.Combine(Codebase.Root, "api", "tests");

    // "<Module>.Tests tests one module's Core and nothing else ... no database, container or web host."
    [Fact]
    public void A_module_test_project_references_its_module_s_Core_and_nothing_else()
    {
        var moduleTests = Codebase.Modules
            .Select(module => (module, Project: Codebase.Projects.SingleOrDefault(project => project.Name == $"{module.Name}.Tests")))
            .Where(found => found.Project is not null)
            .ToList();

        var wrong = moduleTests
            .Where(found => !found.Project!.ProjectReferences.SequenceEqual([$"{found.module.Name}.Core"])
                || found.Project.Packages.Any(IsHostOrDatabasePackage))
            .Select(found => $"{found.Project!.RelativePath}: "
                + string.Join(", ", found.Project.ProjectReferences.Concat(found.Project.Packages)));

        Assert.NotEmpty(moduleTests);
        Assert.Empty(wrong);
    }

    // "Every test class derives from ApiTest ... A class never takes its own IClassFixture<ApiFactory>."
    [Fact]
    public void Every_API_test_class_derives_from_ApiTest()
    {
        var testFiles = Codebase.SourceFiles(Path.Combine(Tests, "Api.Tests"))
            .Select(path => (Path: Codebase.RelativePath(path), Source: File.ReadAllText(path)))
            .Where(file => TestMethod().IsMatch(file.Source))
            .ToList();

        var wrong = testFiles
            .Where(file => !DerivesFromApiTest().IsMatch(file.Source)
                || file.Source.Contains("IClassFixture<ApiFactory>", StringComparison.Ordinal))
            .Select(file => file.Path);

        Assert.NotEmpty(testFiles);
        Assert.Empty(wrong);
    }

    // "Every clock in a test is fixed."
    [Fact]
    public void No_test_reads_the_real_clock()
    {
        var reads = Codebase.SourceFiles(Tests)
            .SelectMany(file => File.ReadLines(file)
                .Select((line, index) => (Line: line, Number: index + 1))
                .Where(read => !read.Line.TrimStart().StartsWith("//", StringComparison.Ordinal)
                    && RealClock().IsMatch(read.Line))
                .Select(read => $"{Codebase.RelativePath(file)}:{read.Number}: {read.Line.Trim()}"));

        Assert.Empty(reads);
    }

    private static bool IsHostOrDatabasePackage(string package) =>
        package.StartsWith("Testcontainers", StringComparison.Ordinal)
        || package is "Microsoft.AspNetCore.Mvc.Testing" or "Respawn" or "Npgsql"
        || package.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal);

    [GeneratedRegex(@"\[(?:Fact|Theory)\b")]
    private static partial Regex TestMethod();

    [GeneratedRegex(@"\bclass\s+\w+\s*\(\s*ApiFactory\s+\w+\s*\)\s*:\s*ApiTest\(")]
    private static partial Regex DerivesFromApiTest();

    [GeneratedRegex(@"\bDateTime(?:Offset)?\.(?:UtcNow|Now|Today)\b")]
    private static partial Regex RealClock();
}
