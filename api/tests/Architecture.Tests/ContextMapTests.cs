using System.Reflection;
using Wolverine.Attributes;

namespace Csiusa.Architecture.Tests;

// context-map.md: the module view. "A new integration event or consumer adds an arrow here in the same
// commit", so the map names every module and every integration event.
public sealed class ContextMapTests
{
    private static readonly string Map = File.ReadAllText(Path.Combine(Codebase.Root, "docs", "architecture", "context-map.md"));

    [Fact]
    public void The_context_map_names_every_module()
    {
        var missing = Codebase.Modules.Select(module => module.Name)
            .Where(name => !Map.Contains($"<b>{name}</b>", StringComparison.Ordinal));

        Assert.Empty(missing);
    }

    [Fact]
    public void The_context_map_has_an_arrow_for_every_integration_event()
    {
        var missing = Codebase.TypesOf(Codebase.IntegrationEvents)
            .Select(type => type.GetCustomAttribute<MessageIdentityAttribute>()?.Alias ?? type.Name)
            .Where(identity => !Map.Contains($"-- \"{identity}", StringComparison.Ordinal));

        Assert.Empty(missing);
    }
}
