using System.Text.RegularExpressions;

namespace Csiusa.Architecture.Tests;

// The Markdown files (the root ones and docs/): every repo path in backticks, written from the root (`api/src/Api/`,
// also inside a command), and every relative link leads to a file or folder that exists. Moving or deleting one updates
// the docs that name it in the same commit. Not checked: folder trees, short names (`Infra/Api`) and links to websites.
public sealed partial class DocumentationTests
{
    private static readonly IReadOnlyList<string> Docs = [.. Directory.EnumerateFiles(Codebase.Root, "*.md")
        .Concat(Directory.EnumerateFiles(Path.Combine(Codebase.Root, "docs"), "*.md", SearchOption.AllDirectories))];

    [Fact]
    public void Every_repo_path_the_docs_name_exists() =>
        Assert.Empty(Docs.SelectMany(file => CodeSpan().Matches(File.ReadAllText(file))
            .SelectMany(span => RepoPath().Matches(span.Value))
            .Where(path => !Path.Exists(Path.Combine(Codebase.Root, path.Value)))
            .Select(path => $"{Codebase.RelativePath(file)}: {path.Value}")));

    [Fact]
    public void Every_relative_link_in_the_docs_leads_somewhere() =>
        Assert.Empty(Docs.SelectMany(file => RelativeLink().Matches(File.ReadAllText(file))
            .Select(link => link.Groups["target"].Value)
            .Where(target => !Path.Exists(Path.Combine(Path.GetDirectoryName(file)!, target)))
            .Select(target => $"{Codebase.RelativePath(file)}: {target}")));

    [GeneratedRegex(@"`[^`\n]+`")]
    private static partial Regex CodeSpan();

    [GeneratedRegex(@"(?<![\w./>-])(api|ui|aspire|docs|scripts|\.githooks|\.github)/[\w./-]*")]
    private static partial Regex RepoPath();

    [GeneratedRegex(@"\]\((?!\w+:|#)(?<target>[^)#\s]+)")]
    private static partial Regex RelativeLink();
}
