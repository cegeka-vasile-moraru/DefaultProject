using Csiusa.Operations.Core.Notifications;
using Microsoft.Extensions.Logging;

namespace Csiusa.Operations.Infra.Email;

// Stand-in until an email provider is chosen: logs the email instead of sending it.
public sealed partial class LoggingEmailSender(ILogger<LoggingEmailSender> logger) : IEmailSender
{
    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        LogEmail(logger, message.To, message.Subject);
        return Task.CompletedTask;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Email to {To}: {Subject} (logging sender, nothing sent)")]
    private static partial void LogEmail(ILogger logger, string to, string subject);
}
