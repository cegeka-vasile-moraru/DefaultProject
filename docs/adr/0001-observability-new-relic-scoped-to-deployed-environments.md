# Observability: New Relic covers Dev/Test/Prod only, local development stays on the Aspire Dashboard

Booking's telemetry runs on OpenTelemetry via Aspire's `ServiceDefaults`, with **New Relic** as the APM backend (per issue #7) reached through New Relic's native OTLP ingest — an exporter endpoint + `api-key` header, no New Relic agent or extra package required.

**New Relic only receives telemetry from deployed environments — Dev, Test, and Prod.** A developer's own machine never exports there; local runs stay on the Aspire Dashboard exclusively. Each deployed instance carries a `developer.name` OTel resource attribute so telemetry from parallel per-developer deployments to the shared Dev tier can still be told apart.

**Why not also export local dev**: New Relic ingest is metered (100GB/mo free tier); every local `dotnet watch` restart or debugging session would burn quota on noise nobody's monitoring, while the Aspire Dashboard already gives full local trace/log visibility for free. Switching the OTLP exporter target between "nowhere" (local) and "New Relic" (deployed) is an environment-variable difference, not a code change.

Refines the observability decision recorded on GitHub issue #7.
