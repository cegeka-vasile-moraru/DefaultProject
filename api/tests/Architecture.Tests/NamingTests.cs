using System.Text.RegularExpressions;

namespace Csiusa.Architecture.Tests;

// Names. Specific, never generic: a generic name invites everything that has no obvious home, and the project turns
// into a dumping ground; if no specific name fits, the code is probably two things, so split it. Domain words come
// from GLOSSARY.md (Booking, Specialist, TimeSlot). Project files are short (Booking.Domain.csproj):
// Directory.Build.props names every assembly and root namespace Csiusa.<ProjectName>.
public sealed partial class NamingTests
{
    // "Name a project, folder or type for the one thing it holds: IntegrationEvents, Email, DAL, not Shared,
    // Common, Utils, Helpers, Misc or Manager."
    private static readonly string[] GenericNames =
        ["Common", "Helper", "Helpers", "Manager", "Managers", "Misc", "Shared", "Util", "Utilities", "Utils"];

    [Fact]
    public void No_project_folder_or_type_has_a_generic_name()
    {
        var folders = Directory.EnumerateDirectories(Codebase.Src, "*", SearchOption.AllDirectories)
            .Where(folder => !Codebase.IsBuildOutput(folder))
            .Where(folder => Path.GetFileName(folder).Split('.').Intersect(GenericNames, StringComparer.OrdinalIgnoreCase).Any())
            .Select(Codebase.RelativePath);
        var types = Codebase.Types
            .Where(type => GenericNames.Any(generic => type.Name.EndsWith(generic, StringComparison.Ordinal)))
            .Select(type => type.FullName!);

        Assert.Empty(folders.Concat(types));
    }

    // "Directory.Build.props names every assembly and root namespace Csiusa.<ProjectName>, so folders and
    // namespaces line up (Csiusa.Booking.Domain.Bookings)." Only the host's top-level Program.cs has no namespace.
    [Fact]
    public void Namespaces_follow_the_folders_below_the_project_s_Csiusa_root_namespace()
    {
        var mismatches = Codebase.SourceFiles(Codebase.Src)
            .Where(file => Path.GetFileName(file) != "Program.cs")
            .Select(file => (file, Declared: NamespaceDeclaration().Match(File.ReadAllText(file)).Groups["namespace"].Value,
                Expected: ExpectedNamespace(file)))
            .Where(found => found.Declared != found.Expected)
            .Select(found => $"{Codebase.RelativePath(found.file)}: \"{found.Declared}\", expected {found.Expected}");

        Assert.Empty(mismatches);
    }

    // "Test projects keep a .Tests suffix."
    [Fact]
    public void Test_projects_keep_the_Tests_suffix()
    {
        var unsuffixed = Codebase.Projects
            .Where(project => project.RelativePath.StartsWith("api/tests/", StringComparison.Ordinal))
            .Where(project => !project.Name.EndsWith(".Tests", StringComparison.Ordinal))
            .Select(project => project.RelativePath);

        Assert.Empty(unsuffixed);
    }

    // Csiusa.<ProjectName>, then one segment per folder between the project and the file.
    private static string ExpectedNamespace(string file)
    {
        var folder = new DirectoryInfo(Path.GetDirectoryName(file)!);
        var segments = new List<string>();
        while (folder.GetFiles("*.csproj").Length == 0)
        {
            segments.Insert(0, folder.Name);
            folder = folder.Parent!;
        }

        var project = Path.GetFileNameWithoutExtension(folder.GetFiles("*.csproj")[0].Name);
        return string.Join('.', segments.Prepend($"Csiusa.{project}"));
    }

    [GeneratedRegex(@"^namespace\s+(?<namespace>[\w.]+)", RegexOptions.Multiline)]
    private static partial Regex NamespaceDeclaration();
}
