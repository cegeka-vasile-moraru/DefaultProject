using System.Text.RegularExpressions;

namespace Csiusa.Architecture.Tests;

// ADR-0008: "Every functionality lives in exactly one module: never in two, and never in the host." The host starts
// the modules and sets up what they share, so it has no endpoint, handler or validator of its own.
// No test can see one functionality split over two modules, or admin logic outside Operations: a review checks those.
public sealed partial class HostTests
{
    [Fact]
    public void The_host_maps_no_endpoint_of_its_own() =>
        Assert.Empty(Codebase.SourceFiles(Path.Combine(Codebase.Src, "Api"))
            .SelectMany(file => EndpointMapping().Matches(File.ReadAllText(file))
                .Select(call => $"{Codebase.RelativePath(file)}: {call.Value}")));

    [Fact]
    public void The_host_has_no_handler_or_validator() =>
        Assert.Empty(Codebase.TypesOf(Codebase.Host)
            .Where(type => type.IsHandler() || type.ValidatorInterfaces().Any())
            .Select(type => type.FullName));

    [GeneratedRegex(@"\.Map(Get|Post|Put|Patch|Delete|Methods|Group|Fallback\w*)?\s*(?=[(<])")]
    private static partial Regex EndpointMapping();
}
