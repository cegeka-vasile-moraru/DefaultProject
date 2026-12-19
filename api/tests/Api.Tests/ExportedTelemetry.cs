using System.Collections;
using System.Collections.Concurrent;
using System.Diagnostics;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;

namespace Csiusa.Api.Tests;

// What the host's OpenTelemetry pipeline exports, caught in memory beside its real exporters: the same sources,
// meters, sampling and processors as in production. Never cleared, since the host's startup is exported once.
public sealed class ExportedTelemetry
{
    public ExportedCollection<Activity> Spans { get; } = new();

    public ExportedCollection<MetricSnapshot> Metrics { get; } = new();

    public ExportedCollection<LogRecord> Logs { get; } = new();
}

// The in-memory exporters add from whichever thread ends a span or writes a log, so the collection is concurrent.
public sealed class ExportedCollection<T> : ICollection<T>
{
    private readonly ConcurrentQueue<T> _items = new();

    public int Count => _items.Count;

    public bool IsReadOnly => false;

    public void Add(T item) => _items.Enqueue(item);

    public void Clear() => _items.Clear();

    public bool Contains(T item) => _items.Contains(item);

    public void CopyTo(T[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);

    public bool Remove(T item) => throw new NotSupportedException();

    public IEnumerator<T> GetEnumerator() => _items.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
