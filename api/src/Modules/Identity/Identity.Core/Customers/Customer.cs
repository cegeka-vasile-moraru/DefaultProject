using Csiusa.DomainModel;

namespace Csiusa.Identity.Core.Customers;

public sealed class Customer : AggregateRoot
{
    private readonly List<SignIn> _signIns = [];

    private Customer() { }

    // More than one once a Customer can connect a second way to sign in, such as Google beside a password.
    public IReadOnlyList<SignIn> SignIns => _signIns;

    public static Customer Create(Guid id, string subject)
    {
        var customer = new Customer { Id = id };
        customer._signIns.Add(SignIn.Create(subject));
        return customer;
    }
}
