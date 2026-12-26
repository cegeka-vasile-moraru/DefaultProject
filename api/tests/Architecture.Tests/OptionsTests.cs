using System.Reflection;

namespace Csiusa.Architecture.Tests;

// A module reads its settings and secrets through options classes, one per feature: named <Feature>Options, with the
// configuration section in a constant called Section that starts with the module's name ("Operations:Email", so the
// secret is Operations__Email__ApiKey). Add<Module>Infra registers each with AddValidatedOptions (ServiceDefaults).
public sealed class OptionsTests
{
    public static TheoryData<string> Modules => Codebase.ModuleNames;

    [Theory]
    [MemberData(nameof(Modules))]
    public void An_options_class_names_its_section_under_its_module(string module)
    {
        var wrong = Codebase.Module(module).Types
            .Where(type => type.IsClass && type.Name.EndsWith("Options", StringComparison.Ordinal))
            .Where(type => type.GetField("Section", BindingFlags.Public | BindingFlags.Static) is not { IsLiteral: true } section
                || section.GetRawConstantValue() is not string name
                || !name.StartsWith($"{module}:", StringComparison.Ordinal))
            .Select(type => $"{type.FullName}: needs public const string Section = \"{module}:<Feature>\"");

        Assert.Empty(wrong);
    }
}
