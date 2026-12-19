# Modules: a Core and an Infra project each, split into five when one grows; each module owns its data

The API is a modular monolith. Each module (Identity, Booking, Operations) is a folder under `api/src/Modules/` with exactly two projects. `<Module>.Core` holds the domain and the use cases (commands, their validators, their Wolverine handlers) and no EF Core or ASP.NET Core: it states what it needs from outside through interfaces (`IBookingRepository`, `IEmailSender`). `<Module>.Infra` references Core and holds everything technical: endpoints, DTOs, the `DbContext` and its migrations, other adapters, and `<Module>Module` with `Add<Module>Module` / `Map<Module>Module`, the only entry points the host calls. Each module owns its data: its own `DbContext`, Postgres schema (`booking`) and migrations. No module reads another's tables or references another's projects. Modules talk through integration events (ADR-0004), or, once one needs another's data synchronously, through an interface in the owning module's Contracts project, never a query message. Code shared by modules lives in `api/src/BuildingBlocks/`, each project named for the one thing it holds.

## Considered options

- **Five projects per module from the start** (Api, Application, Core, Infra, Contracts). Kept as the target, but a module splits only when its own code calls for it, not all modules at once:

  | Project | Holds | Moves from | Split it when |
  |---|---|---|---|
  | `<Module>.Contracts` | DTOs, interfaces for synchronous module-to-module calls | `Infra/Contracts` | another module needs to call this one synchronously |
  | `<Module>.Api` | endpoints | `Infra/Api` | the endpoints grow beyond simple translation (filters, auth policies, versioning) |
  | `<Module>.Application` | commands, handlers, use-case orchestration | `Core/Application` | use cases outgrow a few handlers |
  | `<Module>.Core` | domain only: entities, value objects, repository interfaces | stays | |
  | `<Module>.Infra` | DAL and other technical adapters (email, files, external APIs) | stays | |

  Dependencies then point inward:

  ```
  Api ──► Application ──► Core ◄── Infra
   │           │
   └──► Contracts ◄──┘          other modules ──► Contracts and IntegrationEvents only
  ```

  Contracts depends on nothing in its module, and is the only project of a module another module may reference. Two modules calling each other reference each other's Contracts, never each other's Infra, so no project reference cycle can form. Integration events stay in `BuildingBlocks/IntegrationEvents`.

## Consequences

- "Admin" is an audience, not a module: admin-only endpoints sit in the module that owns the data, behind an authorization policy.
- Health checks are not a module's job: `/health` and `/alive` come from ServiceDefaults, and each module registers checks for what it owns in `Add<Module>Module`, at least its `DbContext`.
- Mappers sit in `Infra/Api`, not in `Contracts/`, because a future Contracts project may not reference Core.
- Checked by `ModuleLayoutTests` (with the steps to add a module), `DependencyTests`, `DataOwnershipTests`, `CoreTests`, `InfraTests`, `ModuleEntryPointTests` and `NamingTests` in `api/tests/Architecture.Tests`.
