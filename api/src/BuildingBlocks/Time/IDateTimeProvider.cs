namespace Csiusa.Time;

// The only way application code reads the current time. Handlers take it as a parameter and pass the
// value into the domain, so tests can fix the clock.
public interface IDateTimeProvider
{
    DateTime UtcNow { get; }
}
