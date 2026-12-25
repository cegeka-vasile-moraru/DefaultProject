using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Csiusa.Architecture.Tests;

// A module reads its settings and secrets through options classes, one per feature: named <Feature>Options, with the
// configuration section in a constant called Section that starts with the module's name ("Operations:Email", so the
// secret is Operations__Email__ApiKey). Add<Module>Infra registers each with a validator and ValidateOnStart, so a
// missing setting stops the app at startup instead of failing the first request that needs it.
public sealed class OptionsTests
{
    public static TheoryData<string> Modules => Codebase.ModuleNames;

    [Theory]
    [MemberData(nameof(Modules))]
    public void An_options_class_names_its_section_under_its_module(string module)
    {
        var wrong = OptionsClasses(module)
            .Where(type => type.GetField("Section", BindingFlags.Public | BindingFlags.Static) is not { IsLiteral: true } section
                || section.GetRawConstantValue() is not string name
                || !name.StartsWith($"{module}:", StringComparison.Ordinal))
            .Select(type => $"{type.FullName}: needs public const string Section = \"{module}:<Feature>\"");

        Assert.Empty(wrong);
    }

    [Theory]
    [MemberData(nameof(Modules))]
    public void A_class_bound_to_configuration_is_named_Options(string module)
    {
        var misnamed = ModuleEntryPointTests.AddModule(module)
            .Where(service => service.ServiceType.IsGenericType
                && service.ServiceType.GetGenericTypeDefinition() == typeof(IConfigureOptions<>))
            .Select(service => service.ServiceType.GenericTypeArguments[0])
            .Where(type => Codebase.Module(module).Types.Contains(type) && !IsOptions(type))
            .Select(type => type.FullName);

        Assert.Empty(misnamed);
    }

    [Theory]
    [MemberData(nameof(Modules))]
    public void An_options_class_is_validated_at_startup(string module)
    {
        var services = ModuleEntryPointTests.AddModule(module);
        var options = OptionsClasses(module).ToList();
        var withoutValidator = options
            .Where(type => !services.Any(service => service.ServiceType == typeof(IValidateOptions<>).MakeGenericType(type)))
            .Select(type => type.FullName)
            .ToList();

        // Which options are validated at startup is internal to .NET, so make each one invalid and see which complain.
        Func<object, bool> alwaysInvalid = _ => false;
        foreach (var type in options)
        {
            services.AddSingleton(
                typeof(IValidateOptions<>).MakeGenericType(type),
                Activator.CreateInstance(typeof(ValidateOptions<>).MakeGenericType(type), null, alwaysInvalid, "Invalid on purpose.")!);
        }

        using var provider = services.BuildServiceProvider();
        var validated = Record.Exception(() => provider.GetService<IStartupValidator>()?.Validate()) switch
        {
            AggregateException several => several.InnerExceptions.OfType<OptionsValidationException>(),
            OptionsValidationException one => [one],
            _ => [],
        };

        Assert.Empty(withoutValidator);
        Assert.Empty(options.Except(validated.Select(failure => failure.OptionsType)).Select(type => type.FullName));
    }

    private static IEnumerable<Type> OptionsClasses(string module) => Codebase.Module(module).Types.Where(IsOptions);

    private static bool IsOptions(Type type) => type.IsClass && type.Name.EndsWith("Options", StringComparison.Ordinal);
}
