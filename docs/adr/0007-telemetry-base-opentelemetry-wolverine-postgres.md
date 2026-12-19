# Telemetry base: OpenTelemetry for Wolverine, Postgres and our own spans, with background noise dropped

ServiceDefaults is the one place telemetry is configured, for every service. Besides ASP.NET Core, HttpClient and runtime instrumentation, it exports Wolverine's ActivitySource and Meter (a span per handled or sent message, message counts and durations), Npgsql's (a span per SQL command, whether EF Core or Wolverine sent it, and connection pool metrics) and every source and meter named `Csiusa.*`. A module adds its own spans and metrics in one static `<Module>Telemetry` class in Core, named `Csiusa.<Module>`, so nothing else registers them. Database spans with no parent are dropped as they start: they are Wolverine polling its tables every few seconds, and each would otherwise be a trace of its own. Wolverine logs every message's start and success at Information, with the message's `[Audit]` ids, and every failed attempt at Error; invoked commands log like queued ones. Startup migrations run in a hosted service, after telemetry starts and before Wolverine, inside a `migrate <DbContext>` span. Everything leaves over OTLP: to the Aspire dashboard locally and to New Relic once deployed (ADR-0001). We chose this so a booking is one trace from the HTTP request through its handler, SQL and integration event, while the metered backend only receives work someone did.

## Considered options

- **`Npgsql.OpenTelemetry` and EF Core instrumentation**: Npgsql 10+ emits its spans and metrics natively, and an EF Core span would only wrap the Npgsql span below it. Not added.
- **Dropping background spans with a sampler**: a sampler decides when a span starts, before Npgsql has set any tag, and it replaces the default parent-based sampler. A processor clearing Recorded on start keeps the default and catches every exporter.
- **Wolverine's default logging (Debug for start and success)**: a message's work is invisible in production logs unless it fails. Information costs two lines per message, and a noisy message can be quieted by its category.
- **Migrating inline after `Build()`, as before**: the tracer provider only exists once the host starts, so the migration was not traced.

## Consequences

- A source or meter not named `Csiusa.*` is never exported. Architecture tests check the names and where a module's telemetry lives.
- A database call made outside any request, message or traced startup step is never exported. Work that should be traced starts an Activity first.
- Message `[Audit]` members are logged and tagged: ids only, never personal data.
- The booking counter counts the domain's decision. A booking whose commit then fails, such as a duplicate id, still counts as confirmed.
- docker-compose sets no OTLP endpoint, so it exports nothing.
- Checked by `TelemetryTests` in `api/tests/Architecture.Tests` (names, and where a module's telemetry lives) and in `api/tests/Api.Tests` (what the host actually exports).
