using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Wolverine;

namespace Csiusa.Architecture.Tests;

// ADR-0008: a module plugs into the host through two methods of one class. Steps 2 and 3 of adding a module
// (all the steps: ModuleLayoutTests):
//   2. Add <Module>Module.cs to Infra with Add<Module>Module and Map<Module>Module (and its validators).
//   3. Reference the Infra project from api/src/Api, call both methods in Program.cs, and register there the
//      migrations of every DbContext the module owns.
public sealed class ModuleEntryPointTests
{
    public static TheoryData<string> Modules => Codebase.ModuleNames;

    public static TheoryData<string> ModulesWithHandlers =>
        [.. Codebase.Modules.Where(module => module.CoreTypes.Any(type => type.IsHandler())).Select(module => module.Name)];

    public static TheoryData<string> ModulesWithValidators =>
        [.. Codebase.Modules.Where(module => module.CoreTypes.Any(type => type.ValidatorInterfaces().Any())).Select(module => module.Name)];

    [Theory]
    [MemberData(nameof(Modules))]
    public void Infra_has_a_public_static_Module_class_with_Add_and_Map_extension_methods(string module)
    {
        var entry = Codebase.Module(module).Infra.GetType($"Csiusa.{module}.Infra.{module}Module");

        Assert.NotNull(entry);
        Assert.True(entry.IsPublic && entry.IsStaticClass(), $"{entry} is not a public static class");
        AssertExtendsAndReturns(entry, $"Add{module}Module", typeof(WolverineOptions));
        AssertExtendsAndReturns(entry, $"Map{module}Module", typeof(IEndpointRouteBuilder));
    }

    // A DbContext without AddMigration<...>() would never be migrated by Database:MigrateOnStartup.
    [Theory]
    [MemberData(nameof(Modules))]
    public void Program_cs_adds_maps_and_migrates_the_module(string module)
    {
        var program = File.ReadAllText(Path.Combine(Codebase.Src, "Api", "Program.cs"));
        var dbContexts = Codebase.Module(module).Infra.GetTypes()
            .Where(type => !type.IsAbstract && type.IsSubclassOf(typeof(DbContext)))
            .Select(type => type.Name);

        Assert.Contains($".Add{module}Module(", program, StringComparison.Ordinal);
        Assert.Contains($".Map{module}Module(", program, StringComparison.Ordinal);
        Assert.All(dbContexts, dbContext => Assert.Contains($"AddMigration<{dbContext}>()", program, StringComparison.Ordinal));
    }

    // "opts.Discovery.IncludeAssembly for the Core assembly once it has a handler": Wolverine scans only the
    // assemblies it is given, and an integration event no handler is found for is dropped without an error.
    [Theory]
    [MemberData(nameof(ModulesWithHandlers))]
    public async Task A_module_whose_Core_has_handlers_adds_Core_to_Wolverine_discovery(string module)
    {
        await using var options = new WolverineOptions();

        AddModule(module, options);

        Assert.Contains(Codebase.Module(module).Core, options.Assemblies);
    }

    // "Its Infra registers them in Add<Module>Module": the validation middleware runs only the validators
    // the container knows, so an unregistered one never runs.
    [Theory]
    [MemberData(nameof(ModulesWithValidators))]
    public async Task A_module_whose_Core_has_validators_registers_them(string module)
    {
        await using var options = new WolverineOptions();

        AddModule(module, options);

        var unregistered = Codebase.Module(module).CoreTypes
            .SelectMany(type => type.ValidatorInterfaces())
            .Where(validator => !options.Services.Any(service => service.ServiceType == validator))
            .Select(validator => validator.ToString());
        Assert.Empty(unregistered);
    }

    private static void AddModule(string module, WolverineOptions options)
    {
        var add = Codebase.Module(module).Infra.GetType($"Csiusa.{module}.Infra.{module}Module")!.GetMethod($"Add{module}Module")!;
        add.Invoke(null, [options, .. add.GetParameters().Skip(1).Select(RegistrationOnlyArgument)]);
    }

    // Both methods extend the builder they configure and return it, so the host can chain them.
    private static void AssertExtendsAndReturns(Type entry, string name, Type builder)
    {
        var method = entry.GetMethod(name, BindingFlags.Public | BindingFlags.Static);

        Assert.NotNull(method);
        Assert.True(method.IsDefined(typeof(ExtensionAttribute), inherit: false), $"{name} is not an extension method");
        Assert.Equal(builder, method.GetParameters()[0].ParameterType);
        Assert.Equal(builder, method.ReturnType);
    }

    // Registering services opens no connection, so a placeholder connection string is enough.
    private static object RegistrationOnlyArgument(ParameterInfo parameter) =>
        parameter.ParameterType == typeof(string)
            ? "Host=registration-only"
            : throw new NotSupportedException($"No placeholder for {parameter.Name} ({parameter.ParameterType}).");
}
