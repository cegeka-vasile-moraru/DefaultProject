using Csiusa.IntegrationEvents.Operations;
using ErrorOr;
using FluentValidation;
using Wolverine.Attributes;

namespace Csiusa.Operations.Core.Admin;

// Fails on purpose, in the way Kind asks for, along the path a real command takes: validator, handler, event.
public sealed record SimulateError([property: Audit] string Kind, string Note);

public enum SimulatedError
{
    BrokenRule,
    NotSignedIn,
    NotAllowed,
    NotFound,
    Conflict,
    UnexpectedFailure,
    HandlerException,
    EventHandled,
    EventFails,
}

public sealed class SimulateErrorValidator : AbstractValidator<SimulateError>
{
    public SimulateErrorValidator()
    {
        RuleFor(command => command.Kind).NotEmpty().IsEnumName(typeof(SimulatedError));
        RuleFor(command => command.Note).NotEmpty().MaximumLength(200);
    }
}

public static class SimulateErrorHandler
{
    public static (ErrorOr<Created> Result, ErrorSimulated? Event) Handle(SimulateError command) =>
        Enum.Parse<SimulatedError>(command.Kind) switch
        {
            SimulatedError.BrokenRule => (Error.Validation("Simulation.BrokenRule", "A simulated business rule was broken."), null),
            SimulatedError.NotSignedIn => (Error.Unauthorized("Simulation.NotSignedIn", "A simulated missing sign-in."), null),
            SimulatedError.NotAllowed => (Error.Forbidden("Simulation.NotAllowed", "A simulated missing permission."), null),
            SimulatedError.NotFound => (Error.NotFound("Simulation.NotFound", "A simulated missing record."), null),
            SimulatedError.Conflict => (Error.Conflict("Simulation.Conflict", "A simulated conflict."), null),
            SimulatedError.UnexpectedFailure => (Error.Failure("Simulation.UnexpectedFailure", "A simulated failure."), null),
            SimulatedError.EventHandled => (Result.Created, new ErrorSimulated(command.Note, Fails: false)),
            SimulatedError.EventFails => (Result.Created, new ErrorSimulated(command.Note, Fails: true)),
            _ => throw new InvalidOperationException("Simulated exception in a command handler."),
        };
}
