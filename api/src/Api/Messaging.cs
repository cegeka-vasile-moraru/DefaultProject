using Csiusa.Validation;
using Wolverine;
using Wolverine.EntityFrameworkCore;
using Wolverine.Postgresql;

namespace Csiusa.Api;

// ADR-0003: Wolverine is both mediator and message bus, on durable local queues with no broker.
internal static class Messaging
{
    // addModules registers each module with Wolverine (Add<Module>Module).
    public static void AddMessaging(this WebApplicationBuilder builder, string connectionString,
        Action<WolverineOptions> addModules)
    {
        builder.Host.UseWolverine(opts =>
        {
            opts.PersistMessagesWithPostgresql(connectionString, "wolverine");
            opts.UseEntityFrameworkCoreTransactions();
            opts.Policies.AutoApplyTransactions();
            opts.Policies.UseDurableLocalQueues();

            // Modular monolith: one message may be handled in several modules, so the Inbox
            // dedupes by message id + destination rather than id alone.
            opts.Durability.MessageIdentity = MessageIdentity.IdAndDestination;

            // Every message logs its start and its success at Information, with its [Audit] members, and every failed
            // attempt at Error (Wolverine's default). Full: a command an endpoint invokes logs like a queued message does.
            // Logs are categorized by message type, so one noisy message is quieted in Logging:LogLevel by its full name.
            opts.Policies.LogMessageStarting(LogLevel.Information);
            opts.Policies.MessageSuccessLogLevel(LogLevel.Information);
            opts.InvokeTracing = InvokeTracingMode.Full;

            // Wolverine's every-10-seconds cluster check would be a trace of its own, with nothing to say.
            opts.Durability.NodeAssignmentHealthCheckTracingEnabled = false;

            // ADR-0006: a command's FluentValidation validators run before its handler, and their failures come back
            // to the endpoint as ErrorOr validation errors, like a domain rule's.
            opts.UseCommandValidation();

            addModules(opts);
        });
    }
}
