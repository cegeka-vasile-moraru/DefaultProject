# Module structure

The API (`api/src/Api`) is a modular monolith. Each module (Users, Booking, Admin) is a
folder under `api/src/Modules/` and a matching solution folder under **2. Modules**.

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
    └── BookingModule.cs       AddBookingModule / MapBookingModule, the module's entry points
```

- **Core** holds the business logic and depends on nothing technical: no EF Core, no ASP.NET Core.
  It says what it needs from storage through interfaces (`IBookingRepository`) that `Infra/DAL`
  implements. Handlers are plain static `Handle` methods; Wolverine still wraps each one in a
  transaction and calls `SaveChanges`, because it sees the `DbContext` behind the repository.
- **Infra** references Core and holds everything technical: endpoints (`Api/`), DTOs
  (`Contracts/`), database (`DAL/`), and the module file that registers it all. The API host
  references only the Infra projects and calls `Add<Module>Module` / `Map<Module>Module`.
- **Endpoints** translate between DTOs and Core: a request DTO becomes a command sent through
  Wolverine's `IMessageBus`; a domain object becomes a response DTO. Domain types never leave
  the module through the API.
- **Each module owns its data**: its own `DbContext`, its own Postgres schema (`booking`), its own
  migrations in `DAL/Migrations`. Modules never read each other's tables.

### Consistency: transactions inside, events between

- **Inside a module, one use case is one transaction.** The handler makes every change the module
  needs, calling domain code directly, and Wolverine commits it all with one `SaveChanges`. Even
  when a use case touches several aggregates, they change together or not at all. Modules use no
  domain events for their own internal reactions: those would run later, in a separate transaction,
  and the module could be seen half-updated.
- **Between modules, communication is eventually consistent, through integration events.** The
  owning module publishes an event declared in its Contracts. The Wolverine Outbox stores it in the
  same transaction as the module's own write, so the event goes out if and only if the write
  commits. The other module handles it in its own transaction, later. This is what Wolverine's
  durable queues are for (ADR-0003).
- Other modules depend on contracts, never on another module's domain.

This is a deliberate choice for a modular monolith (ADR-0004): a module is one database schema, so a
transaction across its aggregates is cheap. It narrows the DDD research's "one aggregate per
transaction" rule to the module boundary.

Today no module talks to another, so there are no integration events and no cross-module project
references. The first one is the trigger to split out the Contracts project (below), so the Core
handler that publishes it can reference the event type.

### Names

Project files are short (`Booking.Core.csproj`); `Directory.Build.props` names every assembly and
root namespace `Csiusa.<ProjectName>`, so folders and namespaces line up
(`Csiusa.Booking.Core.Domain`). Test projects keep a `.Tests` suffix (`Booking.Tests`).

### Adding a module

1. Create `api/src/Modules/<Module>/<Module>.Core` and `<Module>.Infra` with the folders above,
   Infra referencing Core.
2. Add `<Module>Module.cs` to Infra with `Add<Module>Module` (DbContext, repositories, and
   `opts.Discovery.IncludeAssembly` for the Core assembly once it has a handler) and
   `Map<Module>Module`.
3. Reference the Infra project from `api/src/Api`, and call both methods in `Program.cs`.
4. Add both projects to `Csiusa.slnx` under **2. Modules/<Module>/**.

## Later: Api, Application, Core, Infra, Contracts

When a module grows, split it into five projects. Split a module when its own code calls for it,
not all modules at once:

| Project | Holds | Moves from | Split it when |
|---|---|---|---|
| `<Module>.Contracts` | DTOs, integration events, interfaces for synchronous module-to-module calls | `Infra/Contracts` | another module needs to call or listen to this one |
| `<Module>.Api` | endpoints | `Infra/Api` | the endpoints grow beyond simple translation (filters, auth policies, versioning) |
| `<Module>.Application` | commands, handlers, use-case orchestration | `Core/Application` | use cases outgrow a few handlers, or coordinate several aggregates |
| `<Module>.Core` | domain only: entities, value objects, repository interfaces | stays | |
| `<Module>.Infra` | DAL and other technical adapters (email, files, external APIs) | stays | |

Dependencies then point inward:

```
Api ──► Application ──► Core ◄── Infra
 │           │
 └──► Contracts ◄──┘          other modules ──► Contracts only
```

- **Contracts** depends on nothing in the module. It is the only project another module may
  reference: synchronous calls go through an interface declared there and implemented inside the
  owning module; asynchronous ones go through integration events published there.
- **Two modules calling each other** both reference each other's Contracts, never each other's
  Infra, so no project reference cycle can form.
