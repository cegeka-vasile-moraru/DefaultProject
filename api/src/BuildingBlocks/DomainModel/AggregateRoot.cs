namespace Csiusa.DomainModel;

// The entry point of an aggregate: the only object outside code holds and the only one with a repository.
// No domain events (ADR-0004): a use case does all of its module's work in one transaction.
public abstract class AggregateRoot : Entity
{
    protected AggregateRoot(Guid id)
        : base(id)
    {
    }

    protected AggregateRoot() { }
}
