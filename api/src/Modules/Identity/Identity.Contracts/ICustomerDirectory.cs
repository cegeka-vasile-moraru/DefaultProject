using System.Security.Claims;

namespace Csiusa.Identity.Contracts;

// Which Customer a signed-in user is (ADR-0011).
public interface ICustomerDirectory
{
    // Null when the user has never needed to be a Customer: asking does not make them one.
    Task<Guid?> FindIdAsync(ClaimsPrincipal user, CancellationToken cancellationToken);

    // Commits in a transaction of its own, before the caller's.
    Task<Guid> FindOrCreateIdAsync(ClaimsPrincipal user, CancellationToken cancellationToken);
}
