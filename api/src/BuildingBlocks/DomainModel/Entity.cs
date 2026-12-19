namespace Csiusa.DomainModel;

// Something with an identity that lasts: two entities are the same when their type and Id match,
// whatever their other values.
public abstract class Entity
{
    protected Entity(Guid id) => Id = id;

    // For EF Core, which creates the object first and sets its properties after.
    protected Entity() { }

    public Guid Id { get; init; }

    public override bool Equals(object? obj)
    {
        if (obj is null || obj.GetType() != GetType())
        {
            return false;
        }

        return ((Entity)obj).Id == Id;
    }

    public override int GetHashCode() => Id.GetHashCode();
}
