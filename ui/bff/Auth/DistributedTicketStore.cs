using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Caching.Distributed;

namespace Csiusa.Bff.Auth;

// Keeps the session, tokens included, on the server: the cookie only holds its key. By default all of it would be in
// the cookie. Encrypted, because a shared cache would otherwise hold tokens anyone with access to it can use.
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes",
    Justification = "Created by the container.")]
internal sealed class DistributedTicketStore(IDistributedCache cache, IDataProtectionProvider protection) : ITicketStore
{
    private readonly IDataProtector _protector = protection.CreateProtector(typeof(DistributedTicketStore).FullName!);

    public async Task<string> StoreAsync(AuthenticationTicket ticket)
    {
        var key = $"session-{Guid.NewGuid():N}";
        await RenewAsync(key, ticket);
        return key;
    }

    public Task RenewAsync(string key, AuthenticationTicket ticket) => cache.SetAsync(
        key,
        _protector.Protect(TicketSerializer.Default.Serialize(ticket)),
        new DistributedCacheEntryOptions { AbsoluteExpiration = ticket.Properties.ExpiresUtc });

    public async Task<AuthenticationTicket?> RetrieveAsync(string key) =>
        await cache.GetAsync(key) is { } stored
            ? TicketSerializer.Default.Deserialize(_protector.Unprotect(stored))
            : null;

    public Task RemoveAsync(string key) => cache.RemoveAsync(key);
}
