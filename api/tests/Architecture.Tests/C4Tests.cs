using System.Reflection;
using Wolverine.Attributes;

namespace Csiusa.Architecture.Tests;

// README.md: the C4 diagrams. "A new module or integration event updates them in the same commit", so
// the component diagram names every module and every integration event. Nothing else is checked: a new
// container or a changed arrow is on whoever changes the system's shape.
public sealed class C4Tests
{
    private static readonly string Readme = File.ReadAllText(Path.Combine(Codebase.Root, "README.md"));

    [Fact]
    public void The_component_diagram_names_every_module()
    {
        var missing = Codebase.Modules.Select(module => module.Name)
            .Where(name => !Readme.Contains($"<b>{name} module</b>", StringComparison.Ordinal));

        Assert.Empty(missing);
    }

    [Fact]
    public void The_component_diagram_has_an_arrow_for_every_integration_event()
    {
        var missing = Codebase.TypesOf(Codebase.IntegrationEvents)
            .Select(type => type.GetCustomAttribute<MessageIdentityAttribute>()?.Alias ?? type.Name)
            .Where(identity => !Readme.Contains($"-- \"{identity}", StringComparison.Ordinal));

        Assert.Empty(missing);
    }
}
