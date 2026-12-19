namespace Csiusa.Admin.Core.Application;

public sealed record EmailMessage(string To, string Subject, string Body);

// Sending email is Admin's job. Admin.Infra/Email implements this; a real provider replaces the
// logging implementation later.
public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken);
}
