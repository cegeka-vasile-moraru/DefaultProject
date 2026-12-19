# Module structure

The API (`api/src/Api`) is a modular monolith. Each module (Identity, Booking, Operations) is a
folder under `api/src/Modules/` and a matching solution folder under **2. Modules**. Code shared
by modules lives in `api/src/BuildingBlocks/`, under **1. BuildingBlocks**.

| Module | Owns |
|---|---|
| **Identity** | accounts of everyone who signs in (Customers, Specialists, Workshop staff) |
| **Booking** | Bookings and the TimeSlots they take |
| **Operations** | running the business behind the scenes: Notifications (emails, resends, delivery results) and, later, the audit log |

Health checks are not a module's job: `/health` and `/alive` come from ServiceDefaults, and each
module registers checks for what it owns in `Add<Module>Module`: at least its database
(`AddDbContextCheck<BookingDbContext>()`, reported under the DbContext's name). "Admin" is an audience, not a
module: admin-only endpoints sit in the module that owns the data, behind an authorization policy.

`api/tests/Architecture.Tests` checks the rules in this file, in
[`domain-structure.md`](domain-structure.md), the catalog in
[`integration-events.md`](integration-events.md), the module arrows in
[`context-map.md`](context-map.md) and the modules and events in the C4 diagrams of the
[`README.md`](../../README.md) (`C4Tests`), one test class per section. A change to a rule
updates its test in the same commit. The system as a whole is drawn in the README's C4 diagrams.

## Today: Core + Infra

Every module has exactly two projects:

```
api/src/Modules/Booking/
├── Booking.Core/              Csiusa.Booking.Core: domain and use cases
│   ├── Domain/                one folder per aggregate (Bookings/): root, errors, repository interface,
│   │                          Rules/; see domain-structure.md
│   └── Application/           commands, their validators and their Wolverine handlers (use cases)
└── Booking.Infra/             Csiusa.Booking.Infra: everything technical
    ├── Api/                   minimal API endpoints, their Mapperly mappers (BookingMapper), and
    │                          Booking.http: a request for every endpoint, to run from Rider's HTTP Client
    ├── Contracts/             DTOs: API requests and responses
    ├── DAL/                   DbContext, repository implementations, Migrations/
    ├── <Adapter>/             other technical adapters, one folder each (Operations.Infra/Email/)
    └── BookingModule.cs       AddBookingModule / MapBookingModule, the module's entry points
```

- **Core** holds the business logic: no EF Core, no ASP.NET Core. It may use Wolverine, since its
  handlers are Wolverine handlers. It says what it needs from the outside through interfaces
  (`IBookingRepository`, `IEmailSender`) that Infra implements. Handlers are plain static `Handle`
  methods; Wolverine wraps each one in a transaction and calls `SaveChanges`, because it sees the
  `DbContext` behind the repository.
- **Infra** references Core and holds everything technical: endpoints (`Api/`), DTOs
  (`Contracts/`), database (`DAL/`), other adapters, and the module file that registers it all. The
  API host references only the Infra projects and calls `Add<Module>Module` / `Map<Module>Module`.
- **Endpoints** translate between DTOs and Core: a request DTO becomes a command sent through
  Wolverine's `IMessageBus`; a domain object becomes a response DTO. Domain types never leave
  the module through the API. The translation is a Mapperly mapper next to the endpoints
  (below). Every endpoint has a request in `Api/<Module>.http`, beside the endpoints, against
  `{{baseUrl}}`: adding or changing an endpoint updates it in the same commit.
- **Each module owns its data**: its own `DbContext`, its own Postgres schema (`booking`), its own
  migrations in `DAL/Migrations`. Modules never read each other's tables.

## Expected failures and mapping (ADR-0005)

- **Expected failures are values, not exceptions.** A domain method that can fail for a business
  reason returns `ErrorOr<T>` (`Booking.Confirm` returns `ErrorOr<Booking>`). Its errors are static
  fields of one `<Aggregate>Errors` class beside the aggregate root in `Domain/<Aggregates>/`
  (`BookingErrors.TimeSlotEndsBeforeStart`), with a stable code such as
  `Booking.TimeSlot.EndsBeforeStart`. Each invariant is a named business rule that reports one of
  those errors ([`domain-structure.md`](domain-structure.md)). ErrorOr and FluentValidation are the
  only packages Core may use besides Wolverine: neither is a technical dependency (below, "Validating
  commands").
- **A command handler an endpoint invokes** returns a tuple: the `ErrorOr` result first, then any
  integration event, `null` on failure. It checks for errors **before** adding anything to a
  repository: Wolverine calls `SaveChanges` whenever the handler returns, error or not. The
  endpoint asks for the result with `bus.InvokeAsync<ErrorOr<Created>>(...)`, which makes Wolverine
  hand it back instead of publishing it, and the `null` event is never sent.
- **Only `InvokeAsync<T>` with the exact result type receives the result.** Sent any other way
  (`SendAsync`, `PublishAsync`, a durable queue, cascaded from another handler, or invoked with a
  different `T`), the `ErrorOr` is published as an ordinary message nobody handles, and an expected
  failure vanishes with no log, no retry and no dead letter. A command that runs asynchronously
  throws on failure instead, like an integration event handler.
- **Integration event handlers keep throwing.** Wolverine retries a handler that throws and then
  dead-letters the message; a returned error would end the message silently.
- **Endpoints turn errors into HTTP** with `errors.ToProblem()` from `BuildingBlocks/Http`:
  validation errors become one 400 `ValidationProblem` keyed by error code (a domain error) or field
  path (a validator's); otherwise the first other error decides the status (NotFound 404, Conflict
  409, Unauthorized 401, Forbidden 403, anything else 500). Unexpected failures (a lost database, a
  duplicate key at commit) still throw and become a 500.
- **Every error response is a ProblemDetails** (RFC 9457, `application/problem+json`), set up once in
  `Program.cs`: `AddProblemDetails` stamps every one with `instance` (the request path) and
  `traceId`; the exception handler turns an unhandled exception into a 500 and an unreadable request
  body into a 400; status code pages give a bare 404 or 405 a body. Endpoints never build an error
  body by hand.
- **DTOs are mapped by Mapperly**, a source generator: `[Mapper] internal static partial class
  <Module>Mapper` in `Infra/Api/`, not in `Contracts/`, because a future Contracts project may not
  reference Core. Request → command methods use `RequiredMappingStrategy.Source` (every field the
  API accepts must be used); domain → response methods use `RequiredMappingStrategy.Target` (every
  field the API promises must be filled). An unmapped member is a build warning, and warnings fail
  the build. Mapperly stays in Infra: Core builds its integration events by hand.

## Validating commands (ADR-0006)

- **A command's validator is a public sealed `<Command>Validator : AbstractValidator<Command>`, in
  its own file `<Command>Validator.cs` beside the command in `Core/Application`**
  (`ConfirmBookingValidator`). It checks the shape of the input: required fields, lengths, formats.
  Business rules stay in the domain, as named rules returning `<Aggregate>Errors`.
- **Validation runs before the handler, like a MediatR pipeline behavior.** `BuildingBlocks/Validation`
  is Wolverine middleware, switched on once in `Program.cs` with `opts.UseCommandValidation()`. For
  every command with a registered validator it runs all of them before the transaction opens; on
  failure the handler never runs, nothing is saved or published, and the caller gets an `ErrorOr`
  of `Error.Validation` errors keyed by the camelCased field path (`customerId`, `items[0].name`).
  The endpoint turns them into a 400 with `ToProblem()`, exactly like a domain error. Nothing throws.
- **The handler of a validated command returns an `ErrorOr` first**: the validation errors come back
  in it. The host refuses to start otherwise. The `InvokeAsync<T>` rule above applies unchanged:
  sent any other way, a validation failure vanishes like any other returned error.
- **Its Infra registers them in `Add<Module>Module`** with
  `opts.Services.AddValidatorsFromAssemblyContaining<SomeCommand>()`: the middleware runs only the
  validators the container knows.
- **Only the host references `BuildingBlocks/Validation`**; it references nothing but Wolverine,
  FluentValidation and ErrorOr. Core references the `FluentValidation` package only, Infra
  `FluentValidation.DependencyInjectionExtensions`.

## Telemetry (ADR-0007)

ServiceDefaults sends logs, traces and metrics over OTLP once `OTEL_EXPORTER_OTLP_ENDPOINT` is set: the
Aspire AppHost points it at its dashboard, deployed environments at New Relic (ADR-0001). Besides ASP.NET
Core, HttpClient and the runtime, it exports Wolverine (a span per handled or sent message, message
counts and durations), Npgsql (a span per SQL command, EF Core's and Wolverine's alike, and pool
metrics) and every `Csiusa.*` source and meter.

- **Every ActivitySource and Meter in the API is named `Csiusa.<something>`**, or it is never exported.
- **A module's spans and metrics come from one public static `<Module>Telemetry` class in
  Core/Application, its ActivitySource and Meter both named `Csiusa.<Module>`, its metrics
  `csiusa.<module>.<name>`** (`BookingTelemetry`, `csiusa.booking.bookings.confirmed`). Core needs no
  package for it: `System.Diagnostics` is in the BCL. Its spans are children of Wolverine's span for
  the message. Tags carry ids and error codes, never personal data; an expected failure (`ErrorOr`) is
  a tag, not an error status.
- **Every message logs its start and its success at Information, and each failed attempt at Error**:
  one Wolverine policy in `Program.cs`, with `InvokeTracing = Full` so a command an endpoint invokes logs
  like a queued one. A message's `[Audit]` members (ids only) appear in those logs and as span tags.
  Logs are categorized by message type: quiet a noisy one in `Logging:LogLevel:<message full name>`.
- **Database work outside any request, message or startup step is not exported.**
  `BackgroundDatabaseSpanFilter` drops an Npgsql span with no parent: Wolverine polls its tables every
  few seconds, and each poll would be a trace of its own. Wolverine's cluster health check traces are off.
- **Startup work is traced.** `AddMigration<TContext>()` applies a module's migrations in a hosted
  service, as a `migrate <DbContext>` span over its SQL. It is registered after `AddServiceDefaults` and
  before `UseWolverine`: hosted services start in that order, so tracing is on and no handler runs on an
  old schema.

`api/tests/Api.Tests/TelemetryTests` checks what the host actually exports, through in-memory exporters.

## Consistency: transactions inside, events between

- **Inside a module, one use case is one transaction.** The handler makes every change the module
  needs, calling domain code directly, and Wolverine commits it all with one `SaveChanges`. Even
  when a use case touches several aggregates, they change together or not at all. Modules use no
  domain events: an internal reaction would run later, in a separate transaction, and the module
  could be seen half-updated.
- **Between modules, and for outside effects such as email, communication goes through integration
  events.** The publishing handler returns the event (or publishes it through `IMessageBus`). The
  Wolverine Outbox stores it in the same transaction as the module's own write, so it goes out if
  and only if the write commits. The consuming handler runs later, in its own transaction, from a
  durable local queue (ADR-0003).

This is a deliberate choice for a modular monolith (ADR-0004): a module is one database schema, so a
transaction across its aggregates is cheap. It narrows the DDD research's "one aggregate per
transaction" rule to the module boundary.

### Integration events

```
api/src/BuildingBlocks/IntegrationEvents/      Csiusa.IntegrationEvents
└── Booking/                                   one folder per publishing module
    └── BookingConfirmed.cs
```

- **Only integration event records** belong in this project: no logic, no DTOs, no helpers.
- **The folder names the publisher.** `Booking/` holds what the Booking module publishes;
  any module may handle it.
- **Every event has a stable identity**, `[MessageIdentity("<module>.<event>")]`
  (`booking.confirmed`). It is the name stored with the message in the Outbox and Inbox, so moving
  or renaming the type never strands messages in flight.
- **Events are facts in the past tense** (`BookingConfirmed`), carrying ids and the values a
  consumer needs, never domain objects.
- **The consumer's handler lives in its own Core** (`Operations.Core/Application`). Its error policy sits
  next to it, in a static `Configure(HandlerChain chain)`: retry with cooldowns, then the dead-letter
  table. Outside effects such as email can repeat after a crash mid-send; design them to tolerate a
  duplicate.

- **Every event has an entry in [`integration-events.md`](integration-events.md)**: its flow
  (trigger → publishing handler → Outbox → each consuming handler) and each module's effect, in a
  few lines. Adding an event, a publisher or a handler updates the entry in the same commit.

### Returning a value and events together

- **Every published event is named in the handler's signature**, as a tuple item:
  `(ErrorOr<Created> Result, BookingConfirmed? Event)`. Wolverine hands the caller the item whose
  type matches its `InvokeAsync<T>`, and writes every other non-null item to the Outbox in the
  handler's transaction. The signature shows what a use case publishes, and a unit test checks the
  returned tuple without a bus.
- **To return real values**, replace `Created` with a result record defined in Core beside the
  command, such as `ErrorOr<ConfirmBookingResult>`. The endpoint invokes
  `InvokeAsync<ErrorOr<ConfirmBookingResult>>` and maps the result to a response DTO.
- **A result type is never an integration event type.** The item matching `T` goes to the caller
  only: `InvokeAsync<BookingConfirmed>` would swallow the event, and no other module would see it.
- **`OutgoingMessages`** (a list of messages) takes the event's place only when the number or types
  of events vary between runs.
- **An injected `IMessageBus.PublishAsync` is the last resort.** It is still transactional, but the
  effect no longer shows in the signature.
- **Asking another module for data is a synchronous call, not an event**: an interface in the owning
  module's Contracts (see "Later" below), never a query message in `IntegrationEvents`.

## Names

- **Specific, never generic.** Name a project, folder or type for the one thing it holds:
  `IntegrationEvents`, `Email`, `DAL`, not `Shared`, `Common`, `Utils`, `Helpers`, `Misc` or
  `Manager`. A generic name invites everything that has no obvious home, and the project turns into
  a dumping ground. If no specific name fits, the code is probably two things: split it.
- **Domain words come from `CONTEXT.md`** (Booking, Specialist, TimeSlot).
- **Project files are short** (`Booking.Core.csproj`); `Directory.Build.props` names every assembly
  and root namespace `Csiusa.<ProjectName>`, so folders and namespaces line up
  (`Csiusa.Booking.Core.Domain.Bookings`). Test projects keep a `.Tests` suffix (`Booking.Tests`).

## Adding a module

1. Create `api/src/Modules/<Module>/<Module>.Core` and `<Module>.Infra` with the folders above,
   Infra referencing Core. A Core that publishes or handles integration events references
   `BuildingBlocks/IntegrationEvents`. A Core with a domain model (aggregates, business rules) references
   `BuildingBlocks/DomainModel`, and one that needs the current time references `BuildingBlocks/Time`.
   A Core whose use cases can fail references `ErrorOr`; its
   Infra then references `BuildingBlocks/Http` for `ToProblem()`, and `Riok.Mapperly` (with
   `ExcludeAssets="runtime" PrivateAssets="all"`) once it has DTOs to map. A Core with command
   validators references `FluentValidation`, and its Infra `FluentValidation.DependencyInjectionExtensions`.
2. Add `<Module>Module.cs` to Infra with `Add<Module>Module` (DbContext and its health check, repositories, adapters,
   `opts.Discovery.IncludeAssembly` for the Core assembly once it has a handler, and
   `AddValidatorsFromAssemblyContaining` once it has validators) and
   `Map<Module>Module`. Once it has endpoints, add `Api/<Module>.http` beside them, with a request for each.
3. Reference the Infra project from `api/src/Api`, and call both methods in `Program.cs`.
4. Add both projects to `Csiusa.slnx` under **2. Modules/<Module>/**.
5. Once its Core has logic of its own, add `api/tests/<Module>.Tests` (below, "Tests") to `Csiusa.slnx`
   under **4. Tests**.

## Tests

```
api/tests/
├── Booking.Tests/           unit tests of Booking.Core: no database, no Docker
│   ├── Domain/Bookings/     business rules, through the aggregate root (Booking.Confirm)
│   ├── Application/         handlers called directly, with in-memory fakes (InMemoryBookingRepository)
│   └── BookingTestData.cs   the fixed Now, valid ids and a valid command to vary
├── Api.Tests/               the API host against a real Postgres: HTTP and Wolverine, end to end
│   ├── ApiFactory.cs        the host, its Postgres container, the fixed clock, the recorded emails
│   ├── ApiTest.cs           the base of every test class here
│   └── Handlers/            handlers run through Wolverine, below HTTP
└── Architecture.Tests/      the rules in docs/architecture, one test class per section
```

- **`<Module>.Tests` tests one module's Core and nothing else**: it references `<Module>.Core` only,
  with no database, container or web host. Business rules are checked through the domain
  (`Booking.Confirm`); a handler is called as the plain static method it is, with in-memory fakes for
  its interfaces, and the tuple it returns is checked. A module gets its test project once its Core
  has logic of its own.
- **`Api.Tests` shares one host and one Postgres container across the run.** Every test class derives
  from `ApiTest`, which puts it in `ApiCollection` and resets before each test: Respawn empties every
  module's tables (not their migration history, not Wolverine's schema), Wolverine's stored messages
  and the recorded emails are cleared, and the clock goes back to `ApiFactory.Now`. Tests in the
  collection run one at a time. A class never takes its own `IClassFixture<ApiFactory>`: it would
  start a second container and skip the reset.
- **Handler tests (`Api.Tests/Handlers/`) run a handler through Wolverine without HTTP**, with
  `TrackActivity()`: `InvokeAndWaitAsync<ErrorOr<...>>` for a command, as its endpoint invokes it,
  `PublishMessageAndWaitAsync` for an integration event. They then check what was stored, sent and
  handled. They cover what a unit test cannot: the middleware (validation, transaction, Outbox) and
  the handlers an event reaches in other modules.
- **Every clock in a test is fixed**: no test reads `DateTime.UtcNow`, `DateTimeOffset.Now` or
  `DateTime.Today`. Unit tests use a `FakeTimeProvider` at a fixed `Now` (`BookingTestData`);
  `ApiFactory` replaces the host's `IDateTimeProvider` with one over its `Clock`, which a test may
  `Advance`. `TimeProvider` itself stays real, so Wolverine's retries and polling keep real time.
- **Browser end-to-end tests live in `ui/tests/EndToEnd.Tests`**, outside these rules: Playwright's
  Chromium drives the Angular app through the BFF (and the API, once a screen calls it). `WebStack` starts the whole stack once
  per run from the real AppHost (`Aspire.Hosting.Testing`), with `Postgres:DataVolume=false` and a
  free `Web:Port`, so a run never touches the dev database or a dev session's port. The stack runs
  as in local development, real clock included, so these tests check what a user sees, not
  time-dependent rules. `scripts/dotnet-ci.sh` skips them (by namespace);
  `scripts/e2e.sh` and the CI `e2e` job run them.

## Later: Api, Application, Core, Infra, Contracts

When a module grows, split it into five projects. Split a module when its own code calls for it,
not all modules at once:

| Project | Holds | Moves from | Split it when |
|---|---|---|---|
| `<Module>.Contracts` | DTOs, interfaces for synchronous module-to-module calls | `Infra/Contracts` | another module needs to call this one synchronously |
| `<Module>.Api` | endpoints | `Infra/Api` | the endpoints grow beyond simple translation (filters, auth policies, versioning) |
| `<Module>.Application` | commands, handlers, use-case orchestration | `Core/Application` | use cases outgrow a few handlers |
| `<Module>.Core` | domain only: entities, value objects, repository interfaces | stays | |
| `<Module>.Infra` | DAL and other technical adapters (email, files, external APIs) | stays | |

Integration events stay in `BuildingBlocks/IntegrationEvents`.

Dependencies then point inward:

```
Api ──► Application ──► Core ◄── Infra
 │           │
 └──► Contracts ◄──┘          other modules ──► Contracts and IntegrationEvents only
```

- **Contracts** depends on nothing in the module. It is the only project of a module another
  module may reference: a synchronous call goes through an interface declared there and implemented
  inside the owning module.
- **Two modules calling each other** both reference each other's Contracts, never each other's
  Infra, so no project reference cycle can form.
