namespace Csiusa.DomainModel;

public abstract class Entity
{
    protected Entity(Guid id) => Id = id;

    protected Entity() { }

    public Guid Id { get; init; }

    public override bool Equals(object? obj) =>
        obj is not null && obj.GetType() == GetType() && ((Entity)obj).Id == Id;

    public override int GetHashCode() => Id.GetHashCode();
}
