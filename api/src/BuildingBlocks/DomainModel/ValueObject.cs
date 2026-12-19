namespace Csiusa.DomainModel;

// A value with no identity: two value objects are the same when their type and components match
// (a TimeSlot's start and end). Not used yet.
public abstract class ValueObject
{
    public override bool Equals(object? obj)
    {
        if (obj is null || obj.GetType() != GetType())
        {
            return false;
        }

        return ((ValueObject)obj).GetEqualityComponents().SequenceEqual(GetEqualityComponents());
    }

    public override int GetHashCode()
    {
        var hash = default(HashCode);
        foreach (var component in GetEqualityComponents())
        {
            hash.Add(component);
        }

        return hash.ToHashCode();
    }

    // The values that make two instances equal, always in the same order.
    protected abstract IEnumerable<object?> GetEqualityComponents();
}
