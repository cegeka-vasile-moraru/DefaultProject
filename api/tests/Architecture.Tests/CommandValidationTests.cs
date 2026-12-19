using FluentValidation;

namespace Csiusa.Architecture.Tests;

// ADR-0006, validating commands. A validator checks the shape of the input (required fields, lengths, formats);
// business rules stay in the domain, as named rules returning <Aggregate>Errors. The middleware in
// BuildingBlocks/Validation runs every registered validator of a command before the transaction opens, and hands
// the caller an ErrorOr of validation errors keyed by the camelCased field path (customerId, items[0].name).
public sealed class CommandValidationTests
{
    // "A command's validator is a public sealed <Command>Validator : AbstractValidator<Command>, in its own file
    // <Command>Validator.cs beside the command in Core/Application."
    [Fact]
    public void Validators_are_sealed_Command_Validator_classes_in_their_own_file_beside_the_command()
    {
        var validators = Validators.ToList();

        var wrong = validators
            .Where(found => found.Validator.Assembly != found.Module.Core
                || found.Validator.Namespace != $"{found.Module.CoreNamespace}.Application"
                || found.Command.Namespace != found.Validator.Namespace
                || found.Validator is not { IsPublic: true, IsSealed: true }
                || found.Validator.BaseType != typeof(AbstractValidator<>).MakeGenericType(found.Command)
                || found.Validator.Name != $"{found.Command.Name}Validator"
                || !File.Exists(Path.Combine(Codebase.Src, "Modules", found.Module.Name, $"{found.Module.Name}.Core",
                    "Application", $"{found.Validator.Name}.cs")))
            .Select(found => found.Validator.FullName);

        Assert.NotEmpty(validators);
        Assert.Empty(wrong);
    }

    // "The handler of a validated command returns an ErrorOr first": the validation errors come back in it, and
    // the host refuses to start otherwise.
    [Fact]
    public void A_validated_command_s_handler_returns_ErrorOr_first()
    {
        var wrong = Validators
            .Where(found => !Handlers.HandleMethods.Any(handler => Handlers.MessageOf(handler.Handle) == found.Command
                && Handlers.ResultItems(handler.Handle)[0].Type.IsErrorOr()))
            .Select(found => found.Command.FullName);

        Assert.Empty(wrong);
    }

    private static IEnumerable<(AppModule Module, Type Validator, Type Command)> Validators => Codebase.Modules
        .SelectMany(module => module.Types.SelectMany(type => type.ValidatorInterfaces()
            .Select(validates => (module, type, validates.GetGenericArguments()[0]))));
}
