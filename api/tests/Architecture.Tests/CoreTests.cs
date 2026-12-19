using System.Reflection;

namespace Csiusa.Architecture.Tests;

// ADR-0008: Core is the domain and the use cases, with no EF Core and no ASP.NET Core. It may use Wolverine, since
// its handlers are Wolverine handlers, and says what it needs from outside through interfaces its Infra implements
// (IBookingRepository, IEmailSender). Handlers are plain static Handle methods: Wolverine wraps each one in a
// transaction and calls SaveChanges, because it sees the DbContext behind the repository.
//   Domain/       one folder per aggregate (ADR-0009, DomainStructureTests)
//   Application/  commands, their validators and their Wolverine handlers
public sealed class CoreTests
{
    public static TheoryData<string> Modules => Codebase.ModuleNames;

    [Theory]
    [MemberData(nameof(Modules))]
    public void Core_types_live_in_Domain_or_Application(string module)
    {
        var core = Codebase.Module(module);
        var elsewhere = core.CoreTypes
            .Where(type => !type.IsInDomain(core)
                && type.Namespace != $"{core.CoreNamespace}.Application")
            .Select(type => type.FullName);

        Assert.Empty(elsewhere);
    }

    // "Handlers are plain static Handle methods." Infra holds none: Wolverine finds them by name in any
    // assembly it scans.
    [Fact]
    public void Handlers_are_static_classes_with_a_static_Handle_method_in_Core_Application()
    {
        var handlers = Codebase.Modules
            .SelectMany(module => module.Types.Where(type => type.IsHandler()).Select(handler => (module, handler)))
            .ToList();

        var wrong = handlers
            .Where(found => found.handler.Namespace != $"{found.module.CoreNamespace}.Application"
                || !found.handler.IsStaticClass()
                || !found.handler.GetMethods(BindingFlags.Public | BindingFlags.Static).Any(method => method.Name == "Handle"))
            .Select(found => found.handler.FullName);

        Assert.NotEmpty(handlers);
        Assert.Empty(wrong);
    }

    // A handler handles one of two things: a command of its own module, declared as a record beside it, or
    // an integration event from any module.
    [Fact]
    public void A_handler_handles_a_sealed_record_command_beside_it_or_an_integration_event()
    {
        var wrong = Handlers.HandleMethods
            .Where(found => Handlers.MessageOf(found.Handle) is var message
                && !message.IsIntegrationEvent()
                && !(message.Namespace == $"{found.Module.CoreNamespace}.Application" && message.IsSealed && message.IsRecord()))
            .Select(found => Handlers.Describe(found.Handle));

        Assert.Empty(wrong);
    }

    // "It says what it needs from the outside through interfaces (IBookingRepository, IEmailSender) that
    // Infra implements."
    [Theory]
    [MemberData(nameof(Modules))]
    public void Every_interface_Core_declares_is_implemented_in_its_own_Infra(string module)
    {
        var core = Codebase.Module(module);
        var unimplemented = core.CoreTypes
            .Where(type => type.IsInterface)
            .Where(port => !core.InfraTypes.Any(type => type is { IsClass: true, IsAbstract: false } && port.IsAssignableFrom(type)))
            .Select(port => port.FullName);

        Assert.Empty(unimplemented);
    }

    // Domain/<Aggregates>/ holds the aggregate's repository interface, beside its root; Infra's DAL/ implements it.
    [Fact]
    public void Repository_interfaces_live_beside_their_aggregate_root_and_their_implementations_in_DAL()
    {
        var repositories = Codebase.Modules
            .SelectMany(module => module.CoreTypes
                .Where(type => type.IsInterface && type.Name.EndsWith("Repository", StringComparison.Ordinal))
                .SelectMany(repository => module.InfraTypes.Where(repository.IsAssignableFrom).Prepend(repository))
                .Select(type => (module, type)))
            .ToList();

        var misplaced = repositories
            .Where(found => found.type.IsInterface
                ? found.module.Core.GetType($"{found.type.Namespace}.{found.type.Name[1..^"Repository".Length]}") is null
                    || !found.type.IsInDomain(found.module)
                : found.type.Namespace != $"{found.module.InfraNamespace}.DAL")
            .Select(found => found.type.FullName);

        Assert.NotEmpty(repositories);
        Assert.Empty(misplaced);
    }
}
