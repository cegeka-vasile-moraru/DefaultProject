using Csiusa.DomainModel;

namespace Csiusa.Identity.Core.Customers;

public sealed class SignIn : Entity
{
    private SignIn() { }

    // The token's "sub": the sign-in provider's id for this user and way of signing in ("google-oauth2|103547").
    public string Subject { get; private set; } = string.Empty;

    internal static SignIn Create(string subject) => new() { Id = Guid.NewGuid(), Subject = subject };
}
