using Csiusa.IntegrationEvents.Operations;
using Microsoft.Extensions.Logging;
using Wolverine.ErrorHandling;
using Wolverine.Runtime.Handlers;

namespace Csiusa.Operations.Core.Admin;

public static partial class HandleSimulatedErrorHandler
{
    // Short pauses, so the retries and the move to the dead-letter table show in one trace within seconds.
    public static void Configure(HandlerChain chain) =>
        chain.OnAnyException()
            .RetryWithCooldown(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(3))
            .Then.MoveToErrorQueue();

    public static void Handle(ErrorSimulated simulated, ILogger logger)
    {
        if (simulated.Fails)
        {
            throw new InvalidOperationException("Simulated exception in an event handler.");
        }

        LogHandled(logger);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Handled a simulated event")]
    private static partial void LogHandled(ILogger logger);
}
