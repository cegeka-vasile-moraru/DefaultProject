using System.Xml.Linq;

namespace Csiusa.Architecture.Tests;

// A .csproj read as XML: its references are the dependency graph module-structure.md describes.
public sealed class ProjectFile(string path)
{
    private readonly XDocument _xml = XDocument.Load(path);

    public string FilePath { get; } = path;

    public string Name { get; } = Path.GetFileNameWithoutExtension(path);

    public string RelativePath => Codebase.RelativePath(FilePath);

    // Include paths use either slash; normalising them gets the right name on Linux too.
    public IReadOnlyList<string> ProjectReferences => [.. _xml
        .Descendants("ProjectReference")
        .Select(reference => Path.GetFileNameWithoutExtension(Include(reference).Replace('\\', '/')))];

    public IReadOnlyList<XElement> PackageReferences => [.. _xml.Descendants("PackageReference")];

    public IReadOnlyList<string> Packages => [.. PackageReferences.Select(Include)];

    public IReadOnlyList<string> FrameworkReferences => [.. _xml.Descendants("FrameworkReference").Select(Include)];

    // A reference's setting, written either as an attribute or as a child element.
    public static string? Setting(XElement reference, string name) =>
        (string?)reference.Attribute(name) ?? (string?)reference.Element(name);

    public override string ToString() => Name;

    private static string Include(XElement reference) => (string?)reference.Attribute("Include") ?? "";
}
