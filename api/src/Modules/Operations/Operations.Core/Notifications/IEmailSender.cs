namespace Csiusa.Operations.Core.Notifications;

public sealed record EmailMessage(string To, string Subject, string Body);

// Sending email is Operations' job. Operations.Infra/Email implements this; a real provider replaces the
// logging implementation later.
public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken);
}
