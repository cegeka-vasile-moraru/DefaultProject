using System.Xml.Linq;

namespace Csiusa.Architecture.Tests;

// A .csproj read as XML: its references are the dependency graph module-structure.md describes.
public sealed class ProjectFile(string path)
{
    private readonly XDocument xml = XDocument.Load(path);

    public string FilePath { get; } = path;

    public string Name { get; } = Path.GetFileNameWithoutExtension(path);

    public string RelativePath => Codebase.RelativePath(FilePath);

    // Include paths use either slash; normalising them gets the right name on Linux too.
    public IReadOnlyList<string> ProjectReferences => xml
        .Descendants("ProjectReference")
        .Select(reference => Path.GetFileNameWithoutExtension(Include(reference).Replace('\\', '/')))
        .ToList();

    public IReadOnlyList<XElement> PackageReferences => xml.Descendants("PackageReference").ToList();

    public IReadOnlyList<string> Packages => PackageReferences.Select(Include).ToList();

    public IReadOnlyList<string> FrameworkReferences => xml.Descendants("FrameworkReference").Select(Include).ToList();

    // A reference's setting, written either as an attribute or as a child element.
    public static string? Setting(XElement reference, string name) =>
        (string?)reference.Attribute(name) ?? (string?)reference.Element(name);

    public override string ToString() => Name;

    private static string Include(XElement reference) => (string?)reference.Attribute("Include") ?? "";
}
