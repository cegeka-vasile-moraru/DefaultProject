using Wolverine;

namespace Csiusa.Validation;

public static class CommandValidationExtensions
{
    // Validates every command that has a FluentValidation validator in the container before its handler runs.
    // Each module registers its own validators in Add<Module>Module.
    public static WolverineOptions UseCommandValidation(this WolverineOptions opts)
    {
        ArgumentNullException.ThrowIfNull(opts);

        opts.Policies.Add(new CommandValidationPolicy());
        return opts;
    }
}
