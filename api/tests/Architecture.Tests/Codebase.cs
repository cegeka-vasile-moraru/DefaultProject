using System.Reflection;
using System.Runtime.CompilerServices;

namespace Csiusa.Architecture.Tests;

// The codebase as these tests read it: the source folders, the project files and the compiled assemblies.
public static class Codebase
{
    public static string Root { get; } = FindRoot();

    public static string Src { get; } = Path.Combine(Root, "api", "src");

    // A module is a folder under api/src/Modules, so a new module is checked by every test here.
    public static IReadOnlyList<AppModule> Modules { get; } = [.. Directory
        .GetDirectories(Path.Combine(Src, "Modules"))
        .Select(path => new AppModule(Path.GetFileName(path)))
        .OrderBy(module => module.Name, StringComparer.Ordinal)];

    // Every .csproj of the API and its tests.
    public static IReadOnlyList<ProjectFile> Projects { get; } = [.. Directory
        .EnumerateFiles(Path.Combine(Root, "api"), "*.csproj", SearchOption.AllDirectories)
        .Where(path => !IsBuildOutput(path))
        .Select(path => new ProjectFile(path))];

    public static TheoryData<string> ModuleNames => [.. Modules.Select(module => module.Name)];

    public static Assembly Host => Load("Api");

    public static Assembly IntegrationEvents => Load("IntegrationEvents");

    public static Assembly Database => Load("Database");

    public static Assembly Http => Load("Http");

    public static Assembly DomainModel => Load("DomainModel");

    public static Assembly Time => Load("Time");

    public static Assembly Validation => Load("Validation");

    // The types of every module and building block.
    public static IEnumerable<Type> Types => Modules
        .SelectMany(module => module.Types)
        .Concat(TypesOf(IntegrationEvents))
        .Concat(TypesOf(Database))
        .Concat(TypesOf(Http))
        .Concat(TypesOf(DomainModel))
        .Concat(TypesOf(Time))
        .Concat(TypesOf(Validation));

    public static AppModule Module(string name) => Modules.Single(module => module.Name == name);

    public static ProjectFile Project(string name) => Projects.Single(project => project.Name == name);

    // Directory.Build.props names every assembly Csiusa.<ProjectName>.
    public static Assembly Load(string projectName) => Assembly.Load(new AssemblyName($"Csiusa.{projectName}"));

    // The types someone wrote: not nested ones, not the ones the compiler adds, and not the ones source
    // generators add in their own namespace (JasperFx.Generated in every assembly that references Wolverine).
    // NamingTests check from the source that everything written lives under Csiusa.
    public static IReadOnlyList<Type> TypesOf(Assembly assembly) => [.. assembly
        .GetTypes()
        .Where(type => !type.IsNested && !type.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false))
        .Where(type => type.Namespace?.StartsWith("Csiusa.", StringComparison.Ordinal) == true)];

    public static IEnumerable<string> SourceFiles(string directory) => Directory
        .EnumerateFiles(directory, "*.cs", SearchOption.AllDirectories)
        .Where(path => !IsBuildOutput(path));

    public static string RelativePath(string path) => Path.GetRelativePath(Root, path).Replace('\\', '/');

    // bin/ and obj/ hold build output; Internal/Generated holds Wolverine's `codegen write` output.
    public static bool IsBuildOutput(string path)
    {
        var relative = RelativePath(path);
        var segments = relative.Split('/');
        return segments.Contains("bin") || segments.Contains("obj")
            || relative.Contains("/Internal/Generated", StringComparison.Ordinal);
    }

    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Csiusa.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName
            ?? throw new InvalidOperationException("Csiusa.slnx not found above the test output folder.");
    }
}
