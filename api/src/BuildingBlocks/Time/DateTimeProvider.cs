namespace Csiusa.Time;

// Reads .NET's TimeProvider (TimeProvider.System in the host), so a test can swap either this or the
// TimeProvider under it.
public sealed class DateTimeProvider(TimeProvider time) : IDateTimeProvider
{
    public DateTime UtcNow => time.GetUtcNow().UtcDateTime;
}
