# Observability Options Research
Solution: .NET + Angular booking system (Workshop, Specialist, Booking, Service, Customer, TimeSlot, Identity, Notifications), orchestrated with .NET Aspire, containerized with Docker.

Scope: structured logging, OpenTelemetry vs proprietary APM, backend choices (New Relic vs OSS/Seq/Jaeger/Grafana stack/App Insights), and correlation-id propagation from Angular through to ASP.NET Core.

---

## 1. Structured logging in .NET

### Microsoft.Extensions.Logging (MEL) vs Serilog — these are not competitors at the same layer
`Microsoft.Extensions.Logging` (MEL) is the **abstraction** (`ILogger<T>`, `ILoggerFactory`, providers) that ships in the framework and that every ASP.NET Core / Aspire component codes against. Serilog is a **concrete logging implementation** that plugs into MEL as a provider via `Serilog.Extensions.Logging` (`UseSerilog()`), or can be used directly as its own pipeline. In practice almost all serious .NET services use **both**: application and library code calls `ILogger<T>` (MEL abstraction), and Serilog sits underneath as the provider that does structuring, enrichment, and sink fan-out.
- Comparison: https://www.devleader.ca/2026/07/13/serilog-vs-microsoftextensionslogging-which-should-you-use
- Comparison: https://onloupe.com/blog/serilog-vs-mel/

### Structured logging natively in MEL
MEL's own `ILogger.LogInformation("Processing {Item}", item)` already produces **structured** (not just formatted-string) log events — the named placeholders become key/value properties in the log record, not just interpolated text. This is true with or without Serilog.

For performance-sensitive/hot-path logging, .NET 6+ recommends **source-generated logging** via `[LoggerMessage]` on partial methods: it eliminates boxing of value-type arguments, parses the message template once at compile time instead of per call, and avoids `object[]` allocations. The older `LoggerMessage.Define(...)` cacheable-delegate pattern is the pre-.NET-6 / .NET Framework equivalent, now considered legacy for new code.
- Primary source: https://learn.microsoft.com/en-us/dotnet/core/extensions/logging/high-performance-logging

MEL also supports **log scopes** (`ILogger.BeginScope(...)`), which wrap a block of code so that every log written inside it carries the scope's extra structured properties (e.g. a correlation id, a batch id). Scopes are provider-agnostic — console, Serilog, and OpenTelemetry log exporters can all render them, though the console provider needs `Logging:Console:IncludeScopes = true` to display them.
- Primary source: https://learn.microsoft.com/en-us/dotnet/core/extensions/logging/high-performance-logging

### Serilog's added value: enrichment and destructuring
Serilog is the reference implementation of "log events as structured data, not strings." Its extras over bare MEL:
- **Enrichers** — components implementing `ILogEventEnricher.Enrich(LogEvent, ILogEventPropertyFactory)` that attach extra properties to every event (machine name, thread id, environment, application version, etc.), configured with `.Enrich.With<T>()` / `.Enrich.WithThreadId()` etc.
- **`LogContext.PushProperty` / `Enrich.FromLogContext()`** — an ambient, `IDisposable`-scoped way to push a property (e.g. `CorrelationId`) onto all log events written while that context is active — conceptually the same idea as MEL's `BeginScope`, but Serilog-native and slightly more ergonomic for ad hoc property injection.
- **`@` destructuring operator** — `Log.Information("Order {@Order}", order)` serializes a whole object's structure into the event rather than calling `.ToString()`.
- Sources: https://github.com/serilog/serilog/blob/dev/src/Serilog/Core/ILogEventEnricher.cs , https://deepwiki.com/serilog/serilog/2.5-log-context-and-enrichment

### Recommendation-relevant nuance
Because MEL's `ILogger` is already structured and Aspire's `ServiceDefaults` wires OpenTelemetry **logging** directly onto MEL (see §2), a greenfield Aspire solution gets a working structured/exported logging pipeline with **zero** third-party logging library. Serilog remains valuable primarily for: richer enrichment ergonomics, file/rolling-file or other niche sinks, and the very large sink ecosystem (e.g. direct Seq sink) — but it is an addition on top of MEL, not a replacement requirement.

---

## 2. OpenTelemetry vs proprietary APM agents

### What OpenTelemetry .NET provides
The OpenTelemetry .NET SDK instruments **traces, metrics, and logs** through vendor-neutral APIs: `System.Diagnostics.ActivitySource`/`Activity` for tracing (built into the BCL, OTel just adds the SDK/exporters on top), `Meter`/`Instrument` for metrics, and an `ILoggerProvider` bridge for logs. Official getting-started guides exist per signal for ASP.NET Core.
- https://opentelemetry.io/docs/languages/dotnet/
- https://opentelemetry.io/docs/languages/dotnet/traces/getting-started-aspnetcore/
- https://opentelemetry.io/docs/languages/dotnet/metrics/getting-started-aspnetcore/
- https://opentelemetry.io/docs/languages/dotnet/logs/getting-started-aspnetcore/
- https://github.com/open-telemetry/opentelemetry-dotnet

### What .NET Aspire wires up out of the box (verified against the ServiceDefaults template source)
Aspire's project template includes a shared **ServiceDefaults** project referenced by every service, whose `ConfigureOpenTelemetry` extension method does the following (confirmed from the `Extensions.cs` template source and https://aspire.dev/fundamentals/telemetry/, the current canonical URL after `learn.microsoft.com/.../dotnet/aspire/fundamentals/telemetry` redirects there):

- **Logging**: enables OpenTelemetry logging with `IncludeFormattedMessage = true` and `IncludeScopes = true` (so MEL scopes, e.g. a correlation-id scope, flow into exported log records).
- **Metrics**: registers `AddAspNetCoreInstrumentation()`, `AddHttpClientInstrumentation()`, and `AddRuntimeInstrumentation()` (process/GC/thread-pool metrics).
- **Tracing**: registers `AddAspNetCoreInstrumentation()` (with request-path filtering to exclude `/health` and `/alive` probe endpoints) and `AddHttpClientInstrumentation()` for outbound calls; a commented-out hook for gRPC client instrumentation is left as a template extension point.
- **Export**: it checks `builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]`; if set, it calls `UseOtlpExporter()` so all three signals ship over OTLP. A commented-out Azure Monitor exporter block is included as an alternative. If the env var is absent (e.g. some production topologies), OTLP export is simply not enabled.
- **Local dev wiring**: the Aspire **AppHost** automatically injects `OTEL_SERVICE_NAME`, `OTEL_RESOURCE_ATTRIBUTES` (incl. service instance id), and `OTEL_EXPORTER_OTLP_ENDPOINT` (pointing at the Aspire dashboard's OTLP receiver) into every orchestrated project's environment — no manual wiring needed for local runs.
- **Aspire Dashboard**: implements an in-memory OTLP receiver server; it is purely a **local development / debugging console**, not a production backend — it doesn't persist data.

Sources: https://aspire.dev/fundamentals/telemetry/ (redirect target of https://learn.microsoft.com/en-us/dotnet/aspire/fundamentals/telemetry), ServiceDefaults template source at https://github.com/dotnet/aspire (Aspire.ProjectTemplates), corroborated by https://techwatching.dev/posts/aspire-open-telemetry and https://deepwiki.com/dotnet/docs-aspire/3.1-observability-and-telemetry

**Practical implication**: because AddAspNetCoreInstrumentation + AddHttpClientInstrumentation are already registered, distributed trace-context propagation across your services (Booking → Service, Booking → TimeSlot, etc.) via the W3C `traceparent` header works automatically the moment two Aspire-orchestrated services call each other over `HttpClient` — see §4.

### OpenTelemetry vs proprietary APM agent (e.g. New Relic's classic agent)
- A proprietary APM agent (New Relic, Datadog, Dynatrace classic agents) auto-instruments via profiler/bytecode-injection hooks and ships data in a vendor-proprietary wire format to that vendor's backend only — simpler zero-code onboarding, but locks telemetry generation to one vendor's runtime and SDK.
- OpenTelemetry decouples **instrumentation** (vendor-neutral SDK + semantic conventions) from **backend** (any OTLP-compatible receiver) via the OTel Collector as an optional processing/routing hop. Switching backends means changing an exporter endpoint, not re-instrumenting code.
- New Relic itself has moved toward OTel compatibility: its .NET agent now offers "OpenTelemetry API support" (agent captures telemetry emitted via OTel API/instrumented libraries) and, more significantly, New Relic operates a **native OTLP ingest endpoint** so you can skip the New Relic agent entirely and point a stock OTel SDK/Collector at `https://otlp.nr-data.net` with an `api-key` header carrying your license key (gRPC 4317 / HTTP 4318 / 443, TLS 1.2, <1MB payloads, gzip/zstd compression recommended, delta temporality preferred for metrics).
  - https://docs.newrelic.com/docs/apm/agents/manage-apm-agents/opentelemetry-api-support/
  - https://docs.newrelic.com/docs/opentelemetry/best-practices/opentelemetry-otlp/
- Cost model: New Relic's proprietary platform is priced per full-platform user (~$99–$349/mo/user) plus per-GB ingest (~$0.40–$0.60/GB) — https://signoz.io/guides/new-relic-pricing/ (third-party summary; treat as approximate, verify current pricing on newrelic.com before budgeting). Pure-OTel-native backends (SigNoz, CubeAPM, self-hosted Grafana/Tempo/Loki/Prometheus) typically charge per-GB only with no per-seat fee, or are free if self-hosted (infra cost only).

---

## 3. Backend/APM options compared

| Option | Model | Fit notes |
|---|---|---|
| **New Relic** (agent or OTLP ingest) | SaaS, proprietary + OTel-compatible ingest | Fastest full-featured "batteries included" APM (out-of-box dashboards, alerting, error analytics); per-seat + per-GB cost; free tier exists (~100GB/mo) but scales into real money at team+ size. |
| **OpenTelemetry Collector + Grafana (Tempo/Loki/Prometheus)** — "LGTM stack" | OSS, self-hosted or Grafana Cloud | Tempo = traces, Loki = logs, (Mimir/)Prometheus = metrics, Grafana = single UI over all three. Grafana Labs ships a ready-made `docker-otel-lgtm` all-in-one Docker image (Collector + Grafana + Mimir + Loki + Tempo) — very fast to stand up in Docker Compose alongside Aspire. No per-seat licensing; you own ops. https://grafana.com/docs/opentelemetry/collector/ , https://grafana.com/docs/alloy/latest/collect/opentelemetry-to-lgtm-stack/ |
| **Azure Application Insights** (via `Azure.Monitor.OpenTelemetry.AspNetCore` distro) | Azure-native, OTel-based | Official Azure Monitor OTel distro package bundles ASP.NET Core + HttpClient instrumentation and exports to Azure Monitor/App Insights; natural fit if the solution deploys to Azure (Aspire has first-class Azure deployment tooling). Pay-as-you-go per-GB ingest, integrates with Azure RBAC/alerts. https://learn.microsoft.com/en-us/dotnet/api/azure.monitor.opentelemetry.aspnetcore , https://docs.azure.cn/en-us/azure-monitor/app/opentelemetry-configuration |
| **Seq** | OSS core / paid license for teams, self-hosted, .NET-first | Structured **log** server (not a full APM/tracing backend) with a first-class Serilog sink and a query language built around structured properties; runs great as a single Docker container. Weakest fit for traces/metrics — best paired with something else for those, or used log-only. https://github.com/datalust/serilog-sinks-seq , https://seq.readme.io/docs/using-serilog |
| **Jaeger** | OSS, CNCF project, self-hosted | Purpose-built **distributed tracing** backend (not logs/metrics); all-in-one Docker image accepts OTLP directly on 4317/4318. Good minimal option if you only want traces. https://www.jaegertracing.io/ , https://github.com/jaegertracing/jaeger |

Only the Grafana LGTM stack and Azure Application Insights give all three signals (logs+traces+metrics) in one coherent product without combining several single-purpose OSS tools; New Relic gives all three too but as a hosted SaaS with per-seat pricing.

---

## 4. Correlation/trace-id propagation: Angular → ASP.NET Core

### Two different mechanisms — don't conflate them
1. **W3C Trace Context (`traceparent` / `tracestate`)** — the standardized, OpenTelemetry-native mechanism for distributed **tracing**. `traceparent` format is fixed: `version-trace-id-parent-id-trace-flags`, e.g. `00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01` — 2 hex chars version, 32 hex chars (16-byte) trace-id, 16 hex chars (8-byte) parent-id, 2 hex chars trace-flags. `tracestate` is a companion header of vendor-specific key/value pairs, max 32 members, new/modified entries prepended.
   - Spec: https://github.com/w3c/trace-context/blob/main/spec/20-http_request_header_format.md
2. **A custom correlation id header** (commonly `X-Correlation-Id`) — an app-level convention, not a spec, historically used before W3C Trace Context existed and still common for tying together **business-level** log lines (e.g. "show me every log line for this user's booking attempt") independent of tracing infrastructure.

### Generation and propagation on the backend (already true for Aspire out of the box)
- `System.Diagnostics.Activity`/`ActivitySource` are built into the BCL; ASP.NET Core's `AddAspNetCoreInstrumentation()` (registered by Aspire's ServiceDefaults, §2) reads an inbound `traceparent` header and starts the request `Activity` as a **child** of it; outbound `HttpClient` calls instrumented via `AddHttpClientInstrumentation()` automatically **write** `traceparent`/`tracestate` onto the outgoing request from `Activity.Current`. This means service-to-service propagation (Booking API → Service API → TimeSlot API) needs **no custom code** once Aspire's default instrumentation is in place.
   - https://learn.microsoft.com/en-us/dotnet/core/diagnostics/distributed-tracing-instrumentation-walkthroughs
- To surface the trace id in **structured logs** (not just spans), MEL exposes `LoggerFactoryOptions.ActivityTrackingOptions` (`SpanId`, `TraceId`, `ParentId`, `TraceState`, `TraceFlags`, `Baggage`, `Tags`) — set via `logging.Configure(o => o.ActivityTrackingOptions = ActivityTrackingOptions.TraceId | ActivityTrackingOptions.SpanId)` — which pushes those fields into the ambient logging **scope** automatically for every log line written during that Activity, no manual middleware required.
   - https://learn.microsoft.com/en-us/dotnet/api/microsoft.extensions.logging.activitytrackingoptions

### Where a browser-originated id has to start: the client generates it (not the server)
For a request that originates in the Angular SPA, **something has to create the initial identifier before the first HTTP call leaves the browser** — the server can't assign an id to a request it hasn't received yet. Two client-side options:
- **Client mints a full W3C `traceparent`** (via the OpenTelemetry JS/Browser SDK, which generates a spec-compliant random trace-id/parent-id and sets sampling flags) — the "correct" OTel-native approach, letting browser-side spans (e.g. from `@opentelemetry/instrumentation-fetch` or `@opentelemetry/instrumentation-xml-http-request`) join the same distributed trace as the backend. This requires pulling in the OTel Web SDK on the frontend — real extra weight for a small Angular app that doesn't otherwise need browser tracing.
- **Client mints a simple GUID as `X-Correlation-Id`** — trivial to implement (one `crypto.randomUUID()` call in an interceptor), doesn't require any tracing SDK client-side, and is enough to grep/query "all logs for this user interaction" across services, even though it isn't a real trace and won't show up as spans in Tempo/Jaeger/App Insights.

A pragmatic hybrid many teams use: generate a lightweight `X-Correlation-Id` client-side (cheap, no SDK) for human-facing log correlation, and let the *backend's* OTel instrumentation independently own `traceparent` generation for the first hop (ASP.NET Core creates a fresh root `Activity`/trace-id for any request that arrives without one) — then have the ASP.NET Core middleware copy the correlation id into the Activity's **baggage/tags** or into the logging scope so both ids are queryable together.

### Angular-side interceptor pattern (current Angular API, functional interceptors)
Angular's current guidance (angular.dev) favors **functional interceptors** over the older class-based `HttpInterceptor` (both still work, same capability):
```ts
export function correlationIdInterceptor(req: HttpRequest<unknown>, next: HttpHandlerFn) {
  const correlationId = crypto.randomUUID();
  const newReq = req.clone({
    headers: req.headers.append('X-Correlation-Id', correlationId),
  });
  return next(newReq);
}
```
Registered at bootstrap:
```ts
bootstrapApplication(App, {
  providers: [provideHttpClient(withInterceptors([correlationIdInterceptor]))],
});
```
`HttpRequest` is immutable, so headers are added via `.clone({...})`, not mutation — confirmed from the official guide.
- https://angular.dev/guide/http/interceptors

### ASP.NET Core middleware pattern for picking up a custom correlation header
The common pattern (not W3C-standardized, but well established in .NET community practice): a small piece of middleware placed early in the pipeline that (a) reads `X-Correlation-Id` from the inbound request, (b) generates one if absent (so server-originated/internal calls still get an id), (c) writes it back onto the **response** headers for client-side visibility/debugging, and (d) wraps the rest of the pipeline in `logger.BeginScope(new Dictionary<string,object> { ["CorrelationId"] = correlationId })` so every log line for that request — regardless of which class logs it — carries the property automatically, the same mechanism `ActivityTrackingOptions` uses for trace ids.
- https://dev.to/momenqasim/correlation-ids-in-aspnet-core-a-practical-guide-for-backend-engineers-3708
- https://www.ottorinobruni.com/getting-started-with-asp-net-core-middleware-for-better-logging-and-correlation-ids/

---

## References (primary sources used)
- .NET Aspire telemetry (current URL; `learn.microsoft.com/.../dotnet/aspire/fundamentals/telemetry` 301-redirects here): https://aspire.dev/fundamentals/telemetry/
- Aspire ServiceDefaults template source (`dotnet/aspire` repo, `Aspire.ProjectTemplates/templates/aspire-servicedefaults/Extensions.cs`): https://github.com/dotnet/aspire
- OpenTelemetry .NET docs: https://opentelemetry.io/docs/languages/dotnet/ , traces/metrics/logs "getting started ASP.NET Core" subpages under the same host
- OpenTelemetry .NET SDK repo: https://github.com/open-telemetry/opentelemetry-dotnet
- W3C Trace Context spec (traceparent/tracestate format): https://github.com/w3c/trace-context/blob/main/spec/20-http_request_header_format.md
- Microsoft Learn — high-performance / source-generated logging: https://learn.microsoft.com/en-us/dotnet/core/extensions/logging/high-performance-logging
- Microsoft Learn — distributed tracing instrumentation walkthroughs: https://learn.microsoft.com/en-us/dotnet/core/diagnostics/distributed-tracing-instrumentation-walkthroughs
- Microsoft Learn — `ActivityTrackingOptions` enum: https://learn.microsoft.com/en-us/dotnet/api/microsoft.extensions.logging.activitytrackingoptions
- Serilog `ILogEventEnricher` source: https://github.com/serilog/serilog/blob/dev/src/Serilog/Core/ILogEventEnricher.cs
- Serilog log context/enrichment reference: https://deepwiki.com/serilog/serilog/2.5-log-context-and-enrichment
- Serilog-Seq sink: https://github.com/datalust/serilog-sinks-seq ; Seq + Serilog docs: https://seq.readme.io/docs/using-serilog
- Jaeger official site: https://www.jaegertracing.io/ ; repo: https://github.com/jaegertracing/jaeger
- Grafana OTel Collector / LGTM stack docs: https://grafana.com/docs/opentelemetry/collector/ , https://grafana.com/docs/alloy/latest/collect/opentelemetry-to-lgtm-stack/
- Azure Monitor OpenTelemetry distro for ASP.NET Core: https://learn.microsoft.com/en-us/dotnet/api/azure.monitor.opentelemetry.aspnetcore , https://docs.azure.cn/en-us/azure-monitor/app/opentelemetry-configuration
- New Relic OpenTelemetry API support (agent): https://docs.newrelic.com/docs/apm/agents/manage-apm-agents/opentelemetry-api-support/
- New Relic native OTLP ingest: https://docs.newrelic.com/docs/opentelemetry/best-practices/opentelemetry-otlp/
- Angular HTTP interceptors (functional interceptor pattern): https://angular.dev/guide/http/interceptors
- Secondary/community corroboration (used for context, not as primary authority): https://techwatching.dev/posts/aspire-open-telemetry , https://deepwiki.com/dotnet/docs-aspire/3.1-observability-and-telemetry , https://onloupe.com/blog/serilog-vs-mel/ , https://www.devleader.ca/2026/07/13/serilog-vs-microsoftextensionslogging-which-should-you-use , https://signoz.io/guides/new-relic-pricing/ , https://dev.to/momenqasim/correlation-ids-in-aspnet-core-a-practical-guide-for-backend-engineers-3708 , https://www.ottorinobruni.com/getting-started-with-asp-net-core-middleware-for-better-logging-and-correlation-ids/

---

## Recommendation

**Use OpenTelemetry end-to-end, exported via OTLP to a self-hosted Grafana stack (Tempo + Loki + Prometheus, i.e. the "LGTM" Docker image) for local/dev and as the default target; keep Azure Application Insights as the drop-in production option if/when the solution deploys to Azure. Do not adopt New Relic, and do not add Serilog on day one — start with bare `Microsoft.Extensions.Logging` + Aspire's `ServiceDefaults`, and only reach for Serilog if a specific enrichment/sink need shows up.**

Reasoning, given this is specifically a small greenfield project that's learning-weighted, wants real tradeoffs explored, and is already committed to Aspire:

1. **Aspire already decided the instrumentation layer for you.** `ServiceDefaults` wires `AddAspNetCoreInstrumentation`, `AddHttpClientInstrumentation`, `AddRuntimeInstrumentation`, and OTLP export the moment you use the template — for all three signals, across all eight modules. Fighting that (e.g. installing a proprietary agent that wants to own instrumentation itself) means either running two instrumentation systems side by side or ripping out what Aspire gives you for free. Treating OTel as the instrumentation layer and treating "backend" as a swappable OTLP endpoint is the path of least resistance *and* the more educational one — you get to see the OTel Collector/exporter model work exactly as designed.

2. **New Relic adds cost and a second mental model for no clear payoff at this scale.** Its agent-based value proposition (auto-instrumentation with no code) is moot here — Aspire's OTel instrumentation is already auto-wired. Its OTLP-ingest option is technically compatible, but then you're paying New Relic's per-seat + per-GB pricing to view telemetry you could view for free locally via the Aspire Dashboard or a self-hosted Grafana stack. For a learning-weighted greenfield project, New Relic teaches you "how to configure a vendor's ingest endpoint," not "how observability actually works."

3. **Grafana Tempo/Loki/Prometheus is the best learning trade for a project that "wants to explore real tradeoffs."** It forces you to actually understand the three-signal model (why traces, logs, and metrics are different storage/query problems solved by three different specialized engines under one Grafana UI) rather than hiding that behind one vendor's unified product. It runs as a couple of extra containers alongside your existing Docker/Aspire setup (Grafana even ships an all-in-one `docker-otel-lgtm` image for exactly this), costs nothing, and is a skill that transfers to almost any future job (this stack is extremely common in industry). The main honest downside: you own running it, and Loki/Tempo have a real learning curve around retention and query languages (LogQL/TraceQL) — but that learning curve *is* the point for this project's stated goals.

4. **Azure Application Insights is worth keeping in your back pocket, not adopting exclusively**, specifically because Aspire has strong first-class Azure deployment tooling (`azd`) and the official `Azure.Monitor.OpenTelemetry.AspNetCore` distro is just another OTel exporter — swapping to it later is a config change, not a rewrite, since your instrumentation code never targeted a vendor SDK in the first place. This is the practical payoff of choosing OTel now: backend choice stays reversible.

5. **On logging specifically: don't add Serilog until you feel the gap.** MEL's `ILogger` is already structured, Aspire's `ServiceDefaults` already bridges MEL logs into the OTel logging pipeline with scopes included, and `ActivityTrackingOptions` gives you trace-id-in-every-log-line for free. Serilog earns its place when you want richer enrichers, a direct Seq sink for a nicer local query UI, or you hit a MEL limitation — introducing it on day one before you've felt that need would just be cargo-culting a "best practice" without the underlying problem it solves, which cuts against the "explore real tradeoffs" goal.

6. **On correlation ids specifically:** rely on W3C `traceparent`/OTel for all service-to-service propagation (Booking → Service → TimeSlot etc.) since Aspire gives you that automatically. For the Angular → API leg, add a cheap client-generated `X-Correlation-Id` GUID via a functional `HttpInterceptor` (no browser OTel SDK needed — that's real extra weight for a small SPA) and have one small piece of ASP.NET Core middleware fold it into the logging scope alongside the trace id. That gives you both a human-friendly "one id per user action" handle and full distributed traces, for the cost of about 15 lines of code on each side — a good, concrete lesson in the difference between the two mechanisms rather than picking only one.
