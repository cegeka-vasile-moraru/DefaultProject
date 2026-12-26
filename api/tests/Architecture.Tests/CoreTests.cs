using System.Reflection;
using Csiusa.DomainModel;

namespace Csiusa.Architecture.Tests;

// ADR-0008: Core is the domain and the use cases, with no EF Core and no ASP.NET Core. It may use Wolverine, since
// its handlers are Wolverine handlers, and says what it needs from outside through interfaces its Infra implements
// (IBookingRepository, IEmailSender). An interface only declares: every body lives in a class that implements it.
// Handlers are plain static Handle methods: Wolverine wraps each one in a transaction and calls SaveChanges, because
// it sees the DbContext behind the repository.
// Core is a simple vertical slice: one folder per feature, holding everything the feature needs. Its only subfolder is
// Rules/, for the business rules. Folders for technical layers (Domain/, Application/, Handlers/, Validators/) are
// forbidden, at the root and inside a feature. A module that outgrows this, with several features and a complex entity,
// splits Core into the projects <Module>.Domain and <Module>.Application, as Booking did. Both keep a folder per feature,
// and every rule here holds for the two together: use cases in Application, the aggregate and its Rules/ in Domain.
// A use case is one file: the command or query, its validator and its handler. DomainStructureTests cover the
// aggregate; the README's "Inside a module" draws the folders.
public sealed class CoreTests
{
    public static TheoryData<string> Modules => Codebase.ModuleNames;

    [Theory]
    [MemberData(nameof(Modules))]
    public void Core_keeps_everything_but_its_registration_in_a_folder_per_feature_with_only_Rules_inside(string module)
    {
        var core = Codebase.Module(module);
        var elsewhere = core.CoreTypes
            .Where(type => !type.IsInAFeatureFolder(core)
                && !(type.IsInARulesFolder(core) && typeof(IBusinessRule).IsAssignableFrom(type))
                && type.FullName != core.RegistrationClassFullName)
            .Select(type => type.FullName);

        Assert.Empty(elsewhere);
    }

    // "Handlers are plain static Handle methods." Infra holds none: Wolverine finds them by name in any
    // assembly it scans.
    [Fact]
    public void Handlers_are_static_classes_with_a_static_Handle_method_in_a_Core_feature_folder()
    {
        var handlers = Codebase.Modules
            .SelectMany(module => module.Types.Where(type => type.IsHandler()).Select(handler => (module, handler)))
            .ToList();

        var wrong = handlers
            .Where(found => found.handler.Assembly != found.module.Application
                || !found.handler.IsInAFeatureFolder(found.module)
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
                && !(message.Namespace == found.Handle.DeclaringType!.Namespace && message.IsSealed && message.IsRecord()))
            .Select(found => Handlers.Describe(found.Handle));

        Assert.Empty(wrong);
    }

    // "One file per use case": <Command>.cs or <Query>.cs holds the message and <Message>Handler. CommandValidationTests
    // check the validator. A handler of an integration event has its own file: the event lives in IntegrationEvents.
    [Fact]
    public void A_command_or_query_and_its_handler_share_one_file_named_after_it()
    {
        var useCases = Handlers.HandleMethods
            .Where(found => !Handlers.MessageOf(found.Handle).IsIntegrationEvent())
            .ToList();

        var scattered = useCases
            .Where(found => Handlers.MessageOf(found.Handle) is var message
                && (found.Handle.DeclaringType!.Name != $"{message.Name}Handler"
                    || !message.IsDeclaredIn(found.Module, message.Name)
                    || !found.Handle.DeclaringType.IsDeclaredIn(found.Module, message.Name)))
            .Select(found => Handlers.Describe(found.Handle));

        Assert.NotEmpty(useCases);
        Assert.Empty(scattered);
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

    // "An interface only declares": no default implementations, no static members with a body. Covers the
    // BuildingBlocks' interfaces (IBusinessRule, IDateTimeProvider) too.
    [Fact]
    public void Interfaces_declare_members_without_bodies()
    {
        const BindingFlags declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance
            | BindingFlags.Static | BindingFlags.DeclaredOnly;
        var interfaces = Codebase.Types.Where(type => type.IsInterface).ToList();

        var withBodies = interfaces
            .SelectMany(face => face.GetMethods(declared).Where(method => !method.IsAbstract)
                .Select(method => $"{face.FullName}.{method.Name}"));

        Assert.NotEmpty(interfaces);
        Assert.Empty(withBodies);
    }

    // The feature folder holds the aggregate's repository interface, beside its root; Infra's DAL/ implements it.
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
                ? found.module.Domain.GetType($"{found.type.Namespace}.{found.type.Name[1..^"Repository".Length]}") is null
                    || !found.type.IsInAFeatureFolder(found.module)
                : found.type.Namespace != $"{found.module.InfraNamespace}.DAL")
            .Select(found => found.type.FullName);

        Assert.NotEmpty(repositories);
        Assert.Empty(misplaced);
    }
}
