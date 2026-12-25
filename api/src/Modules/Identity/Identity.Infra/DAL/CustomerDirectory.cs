using System.Security.Claims;
using Csiusa.Identity.Contracts;
using Csiusa.Identity.Core.Customers;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Csiusa.Identity.Infra.DAL;

// Not a Wolverine handler, as other use cases are: Wolverine saves after a handler returns, too late for the handler to
// see that a parallel request created the Customer first.
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes",
    Justification = "Created by the service container.")]
internal sealed class CustomerDirectory(IdentityDbContext db) : ICustomerDirectory
{
    public Task<Guid?> FindIdAsync(ClaimsPrincipal user, CancellationToken cancellationToken) =>
        FindIdAsync(SubjectOf(user), cancellationToken);

    public async Task<Guid> FindOrCreateIdAsync(ClaimsPrincipal user, CancellationToken cancellationToken)
    {
        var subject = SubjectOf(user);
        if (await FindIdAsync(subject, cancellationToken) is { } existing)
        {
            return existing;
        }

        var customer = Customer.Create(Guid.NewGuid(), subject);
        db.Customers.Add(customer);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return customer.Id;
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            db.ChangeTracker.Clear();
            return await FindIdAsync(subject, cancellationToken) ?? throw new InvalidOperationException(
                "The sign-in belongs to a Customer, but the Customer was not found.", exception);
        }
    }

    private Task<Guid?> FindIdAsync(string subject, CancellationToken cancellationToken) =>
        db.Customers
            .Where(customer => customer.SignIns.Any(signIn => signIn.Subject == subject))
            .Select(customer => (Guid?)customer.Id)
            .FirstOrDefaultAsync(cancellationToken);

    private static string SubjectOf(ClaimsPrincipal user) =>
        user.FindFirstValue("sub") ?? throw new InvalidOperationException("The user's token has no \"sub\" claim.");
}
