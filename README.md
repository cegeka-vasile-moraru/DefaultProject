# Csiusa

A booking system where Customers reserve a Specialist at a Workshop for a Service at a TimeSlot.
Modeled generically enough to fit either a hair salon or an auto-mechanic shop without redesign. The
words used here and in the code are defined in [`CONTEXT.md`](CONTEXT.md).

The API is a .NET modular monolith (Identity, Booking, Operations) on PostgreSQL; the UI is an
Angular app behind a BFF.

## Run and check

| Command | What it does |
|---|---|
| `dotnet run --project aspire/AppHost` | Runs the whole stack for development: Postgres, API, BFF and the Angular dev server, with the Aspire Dashboard for logs, traces and metrics. Needs Docker and Node. |
| `scripts/dotnet-ci.sh` | The .NET checks exactly as CI runs them: locked restore, format, build, tests, EF model. Needs Docker. |
| `scripts/smoke.sh` | The production-shaped containers from `docker-compose.yml`: books through them, then tears them down. |
| `scripts/e2e.sh` | The browser end-to-end tests: Playwright's Chromium drives the Angular app on the stack the AppHost starts. |

## Architecture

The system at three zoom levels ([C4 model](https://c4model.com)): who uses it, what runs, and what is
inside the API. Anything marked *planned* or *not chosen* is not built yet.

**These diagrams are checked, not just drawn.** A new module or integration event updates them in the
same commit: `C4Tests` (`api/tests/Architecture.Tests`) fails when a module or an event is missing
here. It cannot see the rest, such as a new container or a changed arrow, so check those by eye when
you change the system's shape. Inside the API, the module view is
[`docs/architecture/context-map.md`](docs/architecture/context-map.md).

Level 1 uses Mermaid's C4 syntax. Levels 2 and 3 are flowcharts: Mermaid's C4 layout crosses arrows
once a diagram has a boundary.

### 1. System context

```mermaid
C4Context
    title System context: Csiusa booking system

    Person(customer, "Customer", "Books a Specialist at a Workshop for a Service at a TimeSlot.")
    Person(staff, "Workshop staff", "Specialists and admins of a Workshop.")

    System(csiusa, "Csiusa", "Bookings, the Notifications about them, and the accounts of everyone who signs in.")

    System_Ext(auth0, "Auth0", "Sign-in (OAuth). Planned.")
    System_Ext(email, "Email provider", "Delivers Notifications. Not chosen yet.")
    System_Ext(newrelic, "New Relic", "Telemetry from deployed environments only (ADR-0001).")

    Rel(customer, csiusa, "Books, sees Bookings", "HTTPS")
    Rel(staff, csiusa, "Manages Bookings", "HTTPS")
    Rel(csiusa, auth0, "Signs users in", "OAuth")
    Rel(csiusa, email, "Sends Notifications")
    Rel(csiusa, newrelic, "Traces, metrics, logs", "OTLP")

    UpdateLayoutConfig($c4ShapeInRow="3", $c4BoundaryInRow="1")
```

### 2. Containers

```mermaid
flowchart LR
    customer(["<b>Customer</b><br/>in a browser"])

    subgraph csiusa ["Csiusa"]
        direction LR
        web["<b>Web app</b><br/>Angular<br/>the UI, in the browser"]
        bff["<b>BFF</b><br/>ASP.NET Core, YARP<br/>serves the web app, forwards /api/*,<br/>rate-limits each client IP;<br/>the only public entry point"]
        api["<b>API</b><br/>ASP.NET Core, Wolverine<br/>modular monolith:<br/>Identity, Booking, Operations"]
        db[("<b>PostgreSQL</b><br/>one schema per module (booking),<br/>Wolverine's Outbox, Inbox,<br/>durable queues (wolverine)")]
    end

    email["<b>Email provider</b><br/>not chosen yet"]

    customer -- "HTTPS" --> web
    web -- "/api/*<br/>JSON over HTTPS" --> bff
    bff -- "forwards, /api removed<br/>HTTP" --> api
    api -- "Npgsql" --> db
    api -- "Notifications" --> email
```

Locally, the Aspire AppHost runs all of these, with the Angular dev server serving the web app and
proxying `/api` to the BFF; the Aspire Dashboard shows their telemetry. `docker-compose.yml` runs the
production-shaped containers: there the BFF serves the built web app.

### 3. Components of the API

```mermaid
flowchart LR
    bff["<b>BFF</b><br/>ASP.NET Core, YARP"]

    subgraph api ["API: one process"]
        direction LR
        booking["<b>Booking module</b><br/>Booking.Core, Booking.Infra<br/>confirms and reads Bookings"]
        wolverine["<b>Wolverine</b><br/>mediator and message bus<br/>transaction per handler; Outbox, Inbox,<br/>durable local queues (ADR-0003)"]
        operations["<b>Operations module</b><br/>Operations.Core, Operations.Infra<br/>sends Notifications"]
        identity["<b>Identity module</b><br/>Identity.Core, Identity.Infra<br/>placeholder endpoint only"]
    end

    db[("<b>PostgreSQL</b><br/>booking schema<br/>wolverine schema")]
    email["<b>Email provider</b><br/>not chosen yet"]

    bff -- "POST /bookings<br/>GET /bookings/{id}" --> booking
    booking -- "ConfirmBooking<br/>returns booking.confirmed" --> wolverine
    wolverine -- "booking.confirmed<br/>after commit" --> operations
    booking -- "EF Core" --> db
    wolverine -- "Outbox, Inbox" --> db
    operations -- "confirmation email<br/>(logged for now)" --> email
```

## Documentation

| Where | What |
|---|---|
| [`CONTEXT.md`](CONTEXT.md) | The domain language: Workshop, Specialist, Service, Customer, Booking, TimeSlot, Notification. |
| [`docs/architecture/module-structure.md`](docs/architecture/module-structure.md) | Which project and folder each kind of code belongs in; the rules `Architecture.Tests` checks. |
| [`docs/architecture/domain-structure.md`](docs/architecture/domain-structure.md) | How a module's domain model is laid out. |
| [`docs/architecture/context-map.md`](docs/architecture/context-map.md) | How the modules depend on each other. |
| [`docs/architecture/integration-events.md`](docs/architecture/integration-events.md) | The events modules exchange, and what each one triggers. |
| [`docs/adr/`](docs/adr) | Architecture decision records. |
| [`AGENTS.md`](AGENTS.md) | Instructions for coding agents: issue tracker, domain docs, checks. |
