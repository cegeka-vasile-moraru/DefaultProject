using Csiusa.Database;
using Csiusa.Validation;
using Wolverine;
using Wolverine.EntityFrameworkCore;
using Wolverine.Postgresql;

namespace Csiusa.Api.ServiceRegistration;

internal static class Messaging
{
    public static void AddMessaging(this WebApplicationBuilder builder)
    {
        var connectionString = builder.Configuration.GetAppDbConnectionString();

        builder.Host.UseWolverine(opts =>
        {
            opts.PersistMessagesWithPostgresql(connectionString, "wolverine");
            opts.UseEntityFrameworkCoreTransactions();
            opts.Policies.AutoApplyTransactions();
            opts.Policies.UseDurableLocalQueues();

            opts.Durability.MessageIdentity = MessageIdentity.IdAndDestination;

            opts.Policies.LogMessageStarting(LogLevel.Information);
            opts.Policies.MessageSuccessLogLevel(LogLevel.Information);
            opts.InvokeTracing = InvokeTracingMode.Full;

            opts.Durability.NodeAssignmentHealthCheckTracingEnabled = false;

            opts.UseCommandValidation();
        });
    }
}
