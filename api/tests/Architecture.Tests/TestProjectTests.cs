using System.Text.RegularExpressions;

namespace Csiusa.Architecture.Tests;

// The test projects:
//   api/tests/
//   ├── Booking.Tests/        unit tests of the module's Core (Domain and Application): no database, no Docker
//   │   ├── Bookings/         one folder per feature, as in Core: business rules, through the aggregate root
//   │   │                     (Booking.Confirm), and handlers called directly, with in-memory fakes
//   │   └── BookingTestData.cs  the fixed Now, valid ids and a valid command to vary
//   ├── Api.Tests/            the API host against a real Postgres: HTTP and Wolverine, end to end
//   │   ├── ApiFactory.cs     the host, its Postgres container, the fixed clock, the recorded emails
//   │   ├── ApiTest.cs        the base of every test class here
//   │   └── Handlers/         handlers run through Wolverine, below HTTP
//   └── Architecture.Tests/   the code rules, one test class per topic
// - A module gets its <Module>.Tests once its Core has logic of its own. A handler is called as the plain static
//   method it is, with in-memory fakes for its interfaces, and the tuple it returns is checked.
// - Api.Tests shares one host and one Postgres container across the run; tests in the collection run one at a time.
//   A class never takes its own IClassFixture<ApiFactory>: it would start a second container and skip the reset.
// - Handler tests (Api.Tests/Handlers/) run a handler through Wolverine without HTTP, with TrackActivity():
//   InvokeAndWaitAsync<ErrorOr<...>> for a command, as its endpoint invokes it, PublishMessageAndWaitAsync for an
//   integration event. They cover what a unit test cannot: the middleware (validation, transaction, Outbox) and the
//   handlers an event reaches in other modules.
// - Every clock in a test is fixed: unit tests use a FakeTimeProvider at a fixed Now (BookingTestData); ApiFactory
//   replaces the host's IDateTimeProvider with one over its Clock, which a test may Advance. TimeProvider itself
//   stays real, so Wolverine's retries and polling keep real time.
// - Browser end-to-end tests (ui/tests/EndToEnd.Tests) are outside these rules: they run the real AppHost, real
//   clock included, and check what a user sees. scripts/dotnet-ci.sh skips them; scripts/e2e.sh runs them.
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
            .Where(found => !found.Project!.ProjectReferences.SequenceEqual(found.module.CoreProjects)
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
