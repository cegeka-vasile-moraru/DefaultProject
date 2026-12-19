using System.Runtime.CompilerServices;
using ErrorOr;
using FluentValidation;
using JasperFx;
using JasperFx.CodeGeneration;
using JasperFx.CodeGeneration.Frames;
using Wolverine.Configuration;
using Wolverine.Middleware;
using Wolverine.Runtime.Handlers;

namespace Csiusa.Validation;

// Puts CommandValidator.ValidateAsync in front of every handler whose command has a registered validator,
// before the transaction opens, so an invalid command never touches the database.
internal sealed class CommandValidationPolicy : IHandlerPolicy
{
    public void Apply(IReadOnlyList<HandlerChain> chains, GenerationRules rules, IServiceContainer container)
    {
        foreach (var chain in chains.Where(chain =>
                     container.RegistrationsFor(typeof(IValidator<>).MakeGenericType(chain.MessageType)).Any()))
        {
            var value = ErrorOrValueOf(chain) ?? throw new InvalidOperationException(
                $"{chain.MessageType.FullName} has a validator, but its handler does not return an ErrorOr first, "
                + "so the validation errors would have nowhere to go.");

            var validate = new MethodCall(typeof(CommandValidator), typeof(CommandValidator)
                .GetMethod(nameof(CommandValidator.ValidateAsync))!
                .MakeGenericMethod(chain.MessageType, value));

            if (!rules.TryFindContinuationHandler(chain, validate, out var stopWhenInvalid))
            {
                throw new InvalidOperationException($"Wolverine found no way to stop {chain.MessageType.FullName}'s chain.");
            }

            chain.Middleware.Insert(0, validate);
            chain.Middleware.Insert(1, stopWhenInvalid!);
        }
    }

    // The TValue of a handler returning ErrorOr<TValue>, alone or first in a tuple, possibly in a Task or ValueTask.
    private static Type? ErrorOrValueOf(HandlerChain chain)
    {
        var returned = chain.Handlers[0].Method.ReturnType;
        if (returned.IsGenericType
            && (returned.GetGenericTypeDefinition() == typeof(Task<>) || returned.GetGenericTypeDefinition() == typeof(ValueTask<>)))
        {
            returned = returned.GetGenericArguments()[0];
        }

        if (returned.IsValueType && typeof(ITuple).IsAssignableFrom(returned))
        {
            returned = returned.GetGenericArguments()[0];
        }

        return returned.IsGenericType && returned.GetGenericTypeDefinition() == typeof(ErrorOr<>)
            ? returned.GetGenericArguments()[0]
            : null;
    }
}
