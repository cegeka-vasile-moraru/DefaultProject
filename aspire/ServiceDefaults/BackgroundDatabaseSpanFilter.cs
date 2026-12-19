using System.Diagnostics;
using OpenTelemetry;

namespace Microsoft.Extensions.Hosting;

// Drops database spans that start outside any traced work: Wolverine polls its Postgres tables every few seconds,
// and each poll would otherwise be a trace of its own, filling the backend with noise (and New Relic's metered
// ingest, ADR-0001). A database call inside a request, a handled message or a migration has a parent and is kept.
// Exporters skip a span that is not Recorded. Clearing it on start also drops anything beneath the span; clearing
// it again on end catches a span whose start this processor never saw. Added before any exporter, so it runs first.
internal sealed class BackgroundDatabaseSpanFilter : BaseProcessor<Activity>
{
    internal const string NpgsqlSource = "Npgsql";

    public override void OnStart(Activity data) => Drop(data);

    public override void OnEnd(Activity data) => Drop(data);

    private static void Drop(Activity data)
    {
        ArgumentNullException.ThrowIfNull(data);

        if (data.Source.Name == NpgsqlSource && data.ParentSpanId == default)
        {
            data.ActivityTraceFlags &= ~ActivityTraceFlags.Recorded;
        }
    }
}
