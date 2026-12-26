# Csiusa

A booking system where Customers reserve a Specialist at an Organization for a Service at a TimeSlot.
Modeled generically enough to fit either a hair salon or an auto-mechanic shop without redesign. The
words used here and in the code are defined in [`GLOSSARY.md`](GLOSSARY.md).

The API is a .NET modular monolith (Identity, Booking, Operations) on PostgreSQL; the UI is an
Angular app behind a BFF.

**Not deployed yet, on purpose.** The booking API and its pages are in place, but anyone signed in can manage any
Organization, and roles and real emails are still missing. Until those are in place it runs only on a developer's machine and in CI. What the
first deployment needs is in the ADRs (0008, 0010 and 0012).

## Run and check

| Command | What it does |
|---|---|
| `dotnet run --project aspire/AppHost` | Runs the whole stack for development: Postgres, API, BFF and the Angular dev server, with the Aspire Dashboard for logs, traces and metrics. Its links on the API open Scalar, the API's OpenAPI page. Needs Docker, Node, the [Aspire CLI](https://aspire.dev) and an Infisical login ([Secrets](#secrets)). |
| `scripts/dotnet-ci.sh` | The .NET checks exactly as CI runs them: locked restore, format, build, tests, EF model. Needs Docker. |
| `scripts/e2e.sh` | The browser end-to-end tests: Playwright's Chromium drives the Angular app on the stack the AppHost starts. Needs what the AppHost needs, except Infisical. |
| `scripts/web-ci.sh` | The Angular checks exactly as CI runs them: ESLint (angular-eslint and typescript-eslint, template accessibility included), Prettier, the build, Vitest. Needs Node. In `ui/web`, `npm run lint -- --fix` and `npm run format` fix what they can. |
| `git config core.hooksPath .githooks` | Once per clone: turns on the pre-push hook, which checks the .NET format, the code rules, and the web lint and format before each `git push`. |

### Secrets

Secrets are managed in [Infisical](https://infisical.com), never committed. `.infisical.yaml` links this repo to
its Infisical project; it holds only the project ID, so it is safe to commit. Install the
[Infisical CLI](https://infisical.com/docs/cli/overview) and run `infisical login` once.

The AppHost then loads the `dev` secrets each time it starts, from Rider or the terminal, and
`aspire/AppHost/AppHost.cs` lists with `WithSecrets` which sections each project gets. To start without
Infisical, add `-- --Infisical:Environment= --Postgres:Password=<password>` to the `dotnet run` command: everything
works but signing in.

The database password is `Postgres__Password`. Postgres sets it only when it creates the data volume: after
changing it in Infisical, change it in the database too (`ALTER USER postgres PASSWORD '...'`), or the API can no
longer connect.

A secret is named after the configuration section that holds it, with `__` between the levels:

| Belongs to | Name in Infisical | Example |
|---|---|---|
| A module | `<Module>__<Feature>__<Setting>` | `Operations__Email__ApiKey` |
| The host or the BFF | `<Feature>__<Setting>` | `Auth0__ClientSecret` |
| The AppHost only | `<Resource>__<Setting>` | `Postgres__Password` |

- Spell each level like the options class: `<Module>__<Feature>` is its `Section`, `<Setting>` its property.
- Use two underscores: `Operations_Email_ApiKey` is read as one unknown setting, and nothing reports it.
- Leave the environment out: `Auth0__ClientSecret` has the same name in every environment, with its own value in
  each. Never `PROD_...` or `..._DEV`.
- A section `WithSecrets` does not list for a project never reaches it. Add the section there with its first secret.

Each section is read into an options class that is validated at startup: a missing or invalid setting stops the
app with an error that names it.

Infisical and .NET name the environments differently. Infisical takes only the slug; any other spelling
(`staging`, `production`) fails with a 404:

| Environment | Infisical slug (`Infisical:Environment`, `--env`) | .NET (`ASPNETCORE_ENVIRONMENT`, `DOTNET_ENVIRONMENT`) |
|---|---|---|
| Development | `dev` | `Development` |
| Test | `test` | `Test` |
| Production | `prod` | `Production` |

## Architecture

The system at three zoom levels ([C4 model](https://c4model.com)): who uses it, what runs, and what is
inside the API; then the modules, what is inside one, and what is inside the web app. Anything marked
*planned* or *not chosen* is not built yet.

**These diagrams are checked, not just drawn.** A new module or integration event updates them in the
same commit: `C4Tests` (`api/tests/Architecture.Tests`) fails when a module or an event is missing
here. It cannot see the rest, such as a new container or a changed arrow, so check those by eye when
you change the system's shape.

Level 1 uses Mermaid's C4 syntax. Levels 2 and 3 are flowcharts: Mermaid's C4 layout crosses arrows
once a diagram has a boundary.

### 1. System context

```mermaid
C4Context
    title System context: Csiusa booking system

    Person(customer, "Customer", "Books a Specialist at an Organization for a Service at a TimeSlot.")
    Person(staff, "Organization staff", "Whoever runs an Organization.")

    System(csiusa, "Csiusa", "Bookings, the Notifications about them, and the accounts of everyone who signs in.")

    System_Ext(auth0, "Auth0", "Sign-in with a password or Google (ADR-0010).")
    System_Ext(email, "Email provider", "Delivers Notifications. Not chosen yet.")
    System_Ext(newrelic, "New Relic", "Telemetry from deployed environments only (ADR-0001).")

    Rel(customer, csiusa, "Books, sees Bookings", "HTTPS")
    Rel(staff, csiusa, "Manages the Organization and its Bookings", "HTTPS")
    Rel(csiusa, auth0, "Signs users in", "OpenID Connect")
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
        bff["<b>BFF</b><br/>ASP.NET Core, YARP<br/>signs users in and keeps their session,<br/>serves the web app, forwards /api/*,<br/>rate-limits each client IP;<br/>the only public entry point"]
        api["<b>API</b><br/>ASP.NET Core, Wolverine<br/>modular monolith:<br/>Identity, Booking, Operations"]
        db[("<b>PostgreSQL</b><br/>one schema per module (identity, booking),<br/>Wolverine's Outbox, Inbox,<br/>durable queues (wolverine)")]
    end

    auth0["<b>Auth0</b><br/>sign-in"]
    email["<b>Email provider</b><br/>not chosen yet"]

    customer -- "HTTPS" --> web
    customer -- "signs in" --> auth0
    web -- "/api/*<br/>JSON over HTTPS, session cookie" --> bff
    bff -- "code for tokens, refresh" --> auth0
    bff -- "forwards, /api removed<br/>HTTP, access token" --> api
    api -- "signing keys" --> auth0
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
        booking["<b>Booking module</b><br/>Booking.Domain, Booking.Application,<br/>Booking.Infra<br/>Organizations, their WorkWeeks<br/>and their Bookings"]
        wolverine["<b>Wolverine</b><br/>mediator and message bus<br/>transaction per handler; Outbox, Inbox,<br/>durable local queues (ADR-0003)"]
        operations["<b>Operations module</b><br/>Operations.Core, Operations.Infra<br/>sends Notifications; admin tools"]
        identity["<b>Identity module</b><br/>Identity.Core, Identity.Infra,<br/>Identity.Contracts<br/>Customers and how they sign in"]
    end

    db[("<b>PostgreSQL</b><br/>identity schema<br/>booking schema<br/>wolverine schema")]
    email["<b>Email provider</b><br/>not chosen yet"]

    bff -- "/organizations/*<br/>/bookings/*" --> booking
    booking -- "commands and queries;<br/>the commands return booking.* events" --> wolverine
    bff -- "/operations/admin/*" --> operations
    operations -- "SimulateError<br/>returns operations.error-simulated" --> wolverine
    wolverine -- "booking.requested" --> operations
    wolverine -- "booking.confirmed<br/>after commit, as every event" --> operations
    wolverine -- "booking.declined" --> operations
    wolverine -- "booking.cancelled" --> operations
    wolverine -- "booking.specialist-changed" --> operations
    wolverine -- "operations.error-simulated" --> operations
    booking -- "CustomerId of the signed-in user<br/>ICustomerDirectory, a direct call" --> identity
    identity -- "EF Core" --> db
    booking -- "EF Core" --> db
    wolverine -- "Outbox, Inbox" --> db
    operations -- "an email per event<br/>(logged for now)" --> email
```

### 4. Modules

**Every functionality lives in exactly one module: never in two, and never in the host. All admin logic lives in
Operations.** (ADR-0008)

What each module owns, and how they depend on each other. Solid arrows are in place; dotted ones are
needed but not decided yet (`GLOSSARY.md`, "Open questions"). An arrow points from the module that owns
the fact to the one that reacts to it, and the upstream module never knows its consumers. Between
modules there are only integration events, or a synchronous call through the upstream module's
Contracts (ADR-0004, ADR-0008).

```mermaid
flowchart LR
    Identity["<b>Identity</b><br/>accounts of everyone who signs in"]
    Booking["<b>Booking</b><br/>Organizations, what they offer,<br/>Bookings and the TimeSlots they take"]
    Operations["<b>Operations</b><br/>Notifications: emails, resends, delivery results;<br/>admin: health, simulated errors;<br/>later the audit log"]

    Booking -- "what happened to a Booking (booking.confirmed, ...)<br/>integration events, through the Outbox;<br/>Operations conforms to it" --> Operations
    Identity -- "the CustomerId of the signed-in user<br/>synchronous call, through Identity.Contracts;<br/>Booking stores the id only (ADR-0011)" --> Booking
    Identity -. "the Customer's email address?<br/>emails go to a placeholder for now" .-> Operations
```

### 5. Inside a module

Every module has a Core and an Infra project, and a Contracts project once another module calls it, as Identity has.
Booking has outgrown a single Core, so its Core is two projects, Domain and Application (ADR-0008). The domain model
follows ADR-0009.

```
api/src/Modules/Booking/
├── Booking.Domain/            the domain model: no Wolverine, no EF Core, no ASP.NET Core
│   └── Bookings/              one folder per feature: entity, errors, repository interface
│       └── Rules/             all business rules, one file each
├── Booking.Application/       use cases: no EF Core, no ASP.NET Core
│   ├── Bookings/              the same folder per feature
│   │   └── BookSpecialist.cs  one file per use case: the command or query, its validator and its Wolverine handler
│   └── BookingApplication.cs  AddBookingApplication registers Application's own services
└── Booking.Infra/             everything technical
    ├── Api/                   minimal API endpoints, their Mapperly mapper, Booking.http (a request per endpoint)
    ├── Contracts/             DTOs: API requests and responses
    ├── DAL/                   DbContext, repository implementations, Migrations/ (Postgres schema booking); BookingDatabase.cs registers them
    ├── <Adapter>/             other technical adapters, one folder each (Operations.Infra/Email/)
    ├── BookingInfra.cs        AddBookingInfra registers Infra's own services
    └── BookingModule.cs       AddBookingModule / MapBookingModule, the module's only entry points
api/src/Api/                   the host: Program.cs, and ServiceRegistration/ for what it registers itself (HTTP, sign-in tokens, clock, Wolverine)
api/src/BuildingBlocks/        shared by the modules: Database, DomainModel, IntegrationEvents, Http, Time, Validation
```

In a module with a single Core (Identity, Operations), one folder per feature holds both parts, and `Add<Module>Core`
registers its services. Core is a simple vertical slice, without `Domain/` or `Application/` folders: `CoreTests` hold
the rule, ADR-0008 says why and when a module needs those two as projects.

Each project registers its own services in one method. Infra does it in two steps, because it is also the module's
entry point:

```
Program.cs ──► AddBookingModule                Infra, step 1: only calls each project's registration
                 ├──► AddBookingApplication    Application: handlers, validators
                 └──► AddBookingInfra          Infra, step 2: its own services (AddBookingDatabase, other adapters)
```

### 6. Inside the web app

```
ui/web/src/app/
├── core/                         app-wide services and interceptors (runtime config, session, API calls and their errors, dates)
├── features/<name>/<name>.ts     routed pages, lazy-loaded through their default export; admin pages in features/admin/,
│                                 an Organization's own pages in features/manage/; features/calendar/ is what the calendar pages share
└── shared/components/
    ├── page-layout.ts            header, <main> and footer; rendered once in app.html
    ├── page-footer.ts
    ├── signed-in-area.ts         the parent route of every page that needs a signed-in user
    └── navigation/
        ├── nav-items.ts          the one list of links the desktop and mobile navigation share
        ├── nav-bar-brand.ts
        ├── session-menu.ts       sign in, or who is signed in and sign out
        ├── desktop/              tab bar (md and up)
        └── mobile/               hamburger menu (below md)
```

- **Adding a page**: create `features/<name>/<name>.ts` with a default-exported component, add a lazy
  route in `app.routes.ts`, and add it to `NAV_ITEMS` if it belongs in the navigation.
- **Styling**: Angular Material (M3, `src/styles.scss`) plus Tailwind v4 (`src/tailwind.css`). Material's
  system tokens are mapped to Tailwind colours (`bg-surface`, `text-primary`, …), so light and dark mode
  stay in sync. Roboto is self-hosted through `@fontsource`: no external font CDN.
- **Code style**: `ui/web/.editorconfig` sets 2-space indentation and inherits charset, final newline and
  trailing whitespace from the root `.editorconfig`; Prettier reads both, so `format:check` enforces them.
  Line endings are LF everywhere: `.gitattributes` checks files out with LF on every OS, and Prettier's
  `endOfLine` is `lf`. `prettier-plugin-tailwindcss` sorts Tailwind classes, and `eslint-config-prettier`
  turns off every ESLint rule that would fight Prettier.

## Documentation

| Where | What |
|---|---|
| [`GLOSSARY.md`](GLOSSARY.md) | The domain language: Organization, Specialist, Service, WorkWeek, Customer, Booking and the rest; and its open questions. |
| [`docs/adr/`](docs/adr) | Why the architecture is the way it is: one record per decision. |
| [`api/tests/Architecture.Tests`](api/tests/Architecture.Tests) | The code rules: which project and folder each kind of code belongs in, and how it is written. Each test class's header states its rules and the ADR behind them. |
| [`AGENTS.md`](AGENTS.md) | Instructions for coding agents: issue tracker and domain docs ([`docs/agents/`](docs/agents)), code rules, checks. |
