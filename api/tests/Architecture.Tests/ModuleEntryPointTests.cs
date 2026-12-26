using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Wolverine;

namespace Csiusa.Architecture.Tests;

// ADR-0008: a module plugs into the host through the two methods of one class: Add<Module>Module, which registers
// everything the module needs by calling each of its projects' own registration, and Map<Module>Module. These tests
// check steps 2 and 3 of adding a module (ModuleLayoutTests).
public sealed class ModuleEntryPointTests
{
    public static TheoryData<string> Modules => Codebase.ModuleNames;

    public static TheoryData<string> ModulesWithDbContexts =>
        [.. Codebase.Modules.Where(module => DbContexts(module.Name).Any()).Select(module => module.Name)];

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
        AssertExtendsAndReturns(entry, $"Add{module}Module", typeof(IHostApplicationBuilder));
        AssertExtendsAndReturns(entry, $"Map{module}Module", typeof(IEndpointRouteBuilder));
    }

    // "registers the DbContext, its health check and its migrations": a DbContext without AddMigration<...>() would
    // never be migrated.
    [Theory]
    [MemberData(nameof(ModulesWithDbContexts))]
    public void A_module_registers_each_DbContext_with_a_health_check_and_its_migrations(string module)
    {
        var services = AddModule(module);

        var migrated = services
            .Where(service => service.ServiceType == typeof(IHostedService))
            .Select(service => service.ImplementationFactory?.GetType().GenericTypeArguments[^1])
            .Where(hosted => hosted is { IsGenericType: true, Name: "MigrationHostedService`1" })
            .Select(hosted => hosted!.GenericTypeArguments[0]);
        Assert.Equal(DbContexts(module), migrated);
        Assert.All(DbContexts(module), dbContext => Assert.Contains(services, service => service.ServiceType == dbContext));
        Assert.Contains(services, service => service.ServiceType == typeof(HealthCheckService));
    }

    // Hosted services start in the order they are registered: tracing (AddApi), every module's migrations, then
    // Wolverine (AddMessaging). A module added after AddMessaging could handle messages on an old schema.
    [Theory]
    [MemberData(nameof(Modules))]
    public void The_host_adds_the_module_between_AddApi_and_AddMessaging_and_maps_it(string module)
    {
        var program = File.ReadAllText(Path.Combine(Codebase.Src, "Api", "Program.cs"));

        var api = program.IndexOf("builder.AddApi(", StringComparison.Ordinal);
        var added = program.IndexOf($"builder.Add{module}Module(", StringComparison.Ordinal);
        var messaging = program.IndexOf("builder.AddMessaging(", StringComparison.Ordinal);

        Assert.True(api >= 0 && added > api && messaging > added,
            $"AddApi at {api}, Add{module}Module at {added}, AddMessaging at {messaging}");
        Assert.Contains($".Map{module}Module(", program, StringComparison.Ordinal);
    }

    private static IEnumerable<Type> DbContexts(string module) =>
        Codebase.Module(module).Infra.GetTypes().Where(type => !type.IsAbstract && type.IsSubclassOf(typeof(DbContext)));

    // "opts.Discovery.IncludeAssembly for the Core assembly once it has a handler": Wolverine scans only the
    // assemblies it is given, and an integration event no handler is found for is dropped without an error.
    [Theory]
    [MemberData(nameof(ModulesWithHandlers))]
    public async Task A_module_whose_Core_has_handlers_adds_Core_to_Wolverine_discovery(string module)
    {
        await using var options = new WolverineOptions();

        // ConfigureWolverine registers its lambda as an extension instance, which Wolverine applies as it starts.
        foreach (var extension in AddModule(module).Select(service => service.ImplementationInstance).OfType<IWolverineExtension>())
        {
            extension.Configure(options);
        }

        Assert.Contains(Codebase.Module(module).Application, options.Assemblies);
    }

    // "Its Core registers them in Add<Module>Core": the validation middleware runs only the validators
    // the container knows, so an unregistered one never runs.
    [Theory]
    [MemberData(nameof(ModulesWithValidators))]
    public void A_module_whose_Core_has_validators_registers_them(string module)
    {
        var services = AddModule(module);

        var unregistered = Codebase.Module(module).CoreTypes
            .SelectMany(type => type.ValidatorInterfaces())
            .Where(validator => !services.Any(service => service.ServiceType == validator))
            .Select(validator => validator.ToString());
        Assert.Empty(unregistered);
    }

    // "One registration per project": Add<Module>Module registers nothing itself, only what Core's
    // Add<Module>Core (a split module's Add<Module>Application) and Infra's Add<Module>Infra do. A project with nothing to
    // register has neither.
    [Theory]
    [MemberData(nameof(Modules))]
    public void Add_Module_registers_only_what_each_project_registers(string module)
    {
        var builder = CreateBuilder();
        var (core, infra) = (Codebase.Module(module), Codebase.Module(module).Infra);

        Register(core.Application.GetType(core.RegistrationClassFullName)?.GetMethod($"Add{core.RegistrationClass}"));
        Register(infra.GetType($"Csiusa.{module}.Infra.{module}Infra")?.GetMethod($"Add{module}Infra"));

        Assert.Equal(
            builder.Services.Select(service => service.ServiceType),
            AddModule(module).Select(service => service.ServiceType));

        void Register(MethodInfo? add) => add?.Invoke(null, [.. add.GetParameters().Select(parameter =>
            parameter.ParameterType == typeof(IServiceCollection) ? (object)builder.Services : builder.Configuration)]);
    }

    // Everything Add<Module>Module registers.
    internal static IServiceCollection AddModule(string module)
    {
        var builder = CreateBuilder();

        var add = Codebase.Module(module).Infra.GetType($"Csiusa.{module}.Infra.{module}Module")!.GetMethod($"Add{module}Module")!;
        add.Invoke(null, [builder]);
        return builder.Services;
    }

    // Registering opens no connection, so a placeholder connection string is enough.
    private static HostApplicationBuilder CreateBuilder()
    {
        var builder = Host.CreateEmptyApplicationBuilder(null);
        builder.Configuration["ConnectionStrings:appdb"] = "Host=registration-only";
        return builder;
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
}
