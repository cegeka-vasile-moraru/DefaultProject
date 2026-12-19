using System.Text.Json;
using ErrorOr;
using FluentValidation;
using FluentValidation.Results;
using Wolverine;
using Wolverine.Runtime;

namespace Csiusa.Validation;

// The validation step of every validated command's handler chain, like a MediatR validation behavior.
// CommandValidationPolicy closes it over the command and the value its handler's ErrorOr carries.
public static class CommandValidator
{
    public static async Task<HandlerContinuation> ValidateAsync<TCommand, TValue>(TCommand command,
        IEnumerable<IValidator<TCommand>> validators, MessageContext context, CancellationToken cancellation)
    {
        ArgumentNullException.ThrowIfNull(validators);
        ArgumentNullException.ThrowIfNull(context);

        var failures = new List<ValidationFailure>();
        foreach (var validator in validators)
        {
            var result = await validator.ValidateAsync(command, cancellation).ConfigureAwait(false);
            failures.AddRange(result.Errors);
        }

        if (failures.Count == 0)
        {
            return HandlerContinuation.Continue;
        }

        // Cascaded like a handler's return value: the caller of InvokeAsync<ErrorOr<TValue>> receives it as its result.
        ErrorOr<TValue> errors = failures.ConvertAll(ToError);
        await context.EnqueueCascadingAsync(errors).ConfigureAwait(false);
        return HandlerContinuation.Stop;
    }

    // Keyed by the field the client sent: a command's properties are its request's (Mapperly maps them one to one),
    // and JSON spells them in camelCase (StartsAt -> startsAt, Items[0].Name -> items[0].name).
    private static Error ToError(ValidationFailure failure) => Error.Validation(
        code: string.Join('.', failure.PropertyName.Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName)),
        description: failure.ErrorMessage);
}
