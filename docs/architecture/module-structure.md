# Module structure

The API (`api/src/Api`) is a modular monolith. Each module (Users, Booking, Admin) is a
folder under `api/src/Modules/` and a matching solution folder under **2. Modules**. Code shared
by modules lives in `api/src/BuildingBlocks/`, under **1. BuildingBlocks**.

## Today: Core + Infra

Every module has exactly two projects:

```
api/src/Modules/Booking/
├── Booking.Core/              Csiusa.Booking.Core: domain and use cases
│   ├── Domain/                entities, value objects, repository interfaces
│   └── Application/           commands and their Wolverine handlers (use cases)
└── Booking.Infra/             Csiusa.Booking.Infra: everything technical
    ├── Api/                   minimal API endpoints
    ├── Contracts/             DTOs: API requests and responses
    ├── DAL/                   DbContext, repository implementations, Migrations/
    ├── <Adapter>/             other technical adapters, one folder each (Admin.Infra/Email/)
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
  the module through the API.
- **Each module owns its data**: its own `DbContext`, its own Postgres schema (`booking`), its own
  migrations in `DAL/Migrations`. Modules never read each other's tables.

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
- **The consumer's handler lives in its own Core** (`Admin.Core/Application`). Its error policy sits
  next to it, in a static `Configure(HandlerChain chain)`: retry with cooldowns, then the dead-letter
  table. Outside effects such as email can repeat after a crash mid-send; design them to tolerate a
  duplicate.

Today's flow: `ConfirmBookingHandler` (Booking) stores the Booking and returns `BookingConfirmed`;
`SendBookingConfirmationEmailHandler` (Admin) sends the confirmation email.

## Names

- **Specific, never generic.** Name a project, folder or type for the one thing it holds:
  `IntegrationEvents`, `Email`, `DAL`, not `Shared`, `Common`, `Utils`, `Helpers`, `Misc` or
  `Manager`. A generic name invites everything that has no obvious home, and the project turns into
  a dumping ground. If no specific name fits, the code is probably two things: split it.
- **Domain words come from `CONTEXT.md`** (Booking, Specialist, TimeSlot).
- **Project files are short** (`Booking.Core.csproj`); `Directory.Build.props` names every assembly
  and root namespace `Csiusa.<ProjectName>`, so folders and namespaces line up
  (`Csiusa.Booking.Core.Domain`). Test projects keep a `.Tests` suffix (`Booking.Tests`).

## Adding a module

1. Create `api/src/Modules/<Module>/<Module>.Core` and `<Module>.Infra` with the folders above,
   Infra referencing Core. A Core that publishes or handles integration events references
   `BuildingBlocks/IntegrationEvents`.
2. Add `<Module>Module.cs` to Infra with `Add<Module>Module` (DbContext, repositories, adapters, and
   `opts.Discovery.IncludeAssembly` for the Core assembly once it has a handler) and
   `Map<Module>Module`.
3. Reference the Infra project from `api/src/Api`, and call both methods in `Program.cs`.
4. Add both projects to `Csiusa.slnx` under **2. Modules/<Module>/**.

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
