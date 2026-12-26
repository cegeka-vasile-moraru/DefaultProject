# Modules: a Core and an Infra project each, split into five when one grows; each module owns its data

The API is a modular monolith. Each module (Identity, Booking, Operations) starts with two projects: `<Module>.Core`, the domain and the use cases, and `<Module>.Infra`, everything technical. The README's "Inside a module" draws the folders; the tests listed under Consequences hold the rules.

**Core knows nothing technical.** It has no EF Core and no ASP.NET Core, and states what it needs from outside through interfaces (`IBookingRepository`, `IEmailSender`) that Infra implements. The domain can then be read and tested without a database or a web server.

**Core is a simple vertical slice.** One folder per feature holds everything the feature needs, and one file holds a whole use case, because those are read and changed together. Folders for technical layers (`Domain/`, `Application/`) are forbidden. A module that has several features and a complex entity does need that separation, and gets it as projects: `<Module>.Domain` and `<Module>.Application` replace Core. Booking is the first: Organizations, Services, Specialists, WorkWeeks and Bookings check each other in one transaction (ADR-0012). Both projects keep one folder per feature, and its endpoints and DTOs stay in Infra.

**Each project registers its own services, and the host adds a module in one line.** `Add<Module>Module` registers nothing itself: it calls the registration of each project in the module, so a project split off later brings its own. Nothing about a module's inside is listed in the host.

**The order in `Program.cs` matters.** The modules sit between `AddApi` (tracing) and `AddMessaging` (Wolverine). Hosted services start in the order they are registered, so migrations are traced and finish before any handler runs.

**Every functionality lives in exactly one module: never in two, and never in the host.** There is then one place to look for it, to change it and to test it. The host only starts the modules, and the BFF only forwards to them.

**Each module owns its data**: its own `DbContext`, Postgres schema and migrations. No module reads another's tables or references another's projects. Modules talk through integration events (ADR-0004), or, once one needs another's data synchronously, through an interface in the owning module's Contracts project, never a query message. Code shared by modules lives in `api/src/BuildingBlocks/`, each project named for the one thing it holds.

## Considered options

- **Five projects per module from the start** (Api, Application, Domain, Infra, Contracts). Kept as the target, but a module splits only when its own code calls for it, not all modules at once:

  | Project | Holds | Moves from | Split it when |
  |---|---|---|---|
  | `<Module>.Contracts` | DTOs, interfaces for synchronous module-to-module calls | `Infra/Contracts` | another module needs to call this one synchronously |
  | `<Module>.Api` | endpoints | `Infra/Api` | the endpoints grow beyond simple translation (filters, auth policies, versioning) |
  | `<Module>.Domain` | entities, value objects, rules, errors, repository interfaces | Core's feature folders | the module has several features and a complex entity; always together with Application |
  | `<Module>.Application` | commands, validators, handlers, the other interfaces they need (`IEmailSender`) | Core's feature folders | together with Domain: the two replace Core |
  | `<Module>.Infra` | DAL and other technical adapters (email, files, external APIs) | stays | |

  Dependencies then point inward:

  ```
  Api ──► Application ──► Domain
   │        │     ▲          ▲
   │        │     └── Infra ─┘
   └──► Contracts               other modules ──► Contracts and IntegrationEvents only
  ```

  Contracts depends on nothing in its module, and is the only project of a module another module may reference. Two modules calling each other reference each other's Contracts, never each other's Infra, so no project reference cycle can form. Integration events stay in `BuildingBlocks/IntegrationEvents`.

- **`Domain/` and `Application/` folders inside Core.** How Core started. For a module with one feature they spread a single use case over several folders, and a folder does not stop the domain from using the application code; a project reference does. So a small module has neither, and a grown one has both as projects.

- **The host registering each module's database and migrations** (a call per module, and a list of `DbContext`s to migrate). The start order was fixed in one host method, but adding a `DbContext` meant editing the host in two more places. Replaced by `Add<Module>Database`, called by the module itself; a test keeps the order in `Program.cs`.

## Consequences

- **All admin logic lives in Operations**. Admin means running the platform: health, simulated errors, later the audit log. An Organization managing its own Services, Specialists and WorkWeeks is not admin but what the Booking module is for, and lives there. The admin tools sit under `/operations/admin`, so one authorization policy covers them. That policy must require the admin role, not only a sign-in, because Customers sign in too, and must exist before the first deployment. When an admin feature needs another module's data or a change to it, Operations calls that module's Contracts; the rules and the tables stay in the module that owns them.
- The one part of the admin tools outside Operations is what no module can cause: the BFF's own errors, 429 and 502 (`ui/bff/ErrorSimulation.cs`). They sit under the same address, and need the same policy in the BFF.
- Health checks are not a module's job: `/health` and `/alive` come from ServiceDefaults, and each module registers checks for what it owns: its `DbContext`'s in `Add<Module>Database`, any other in `Add<Module>Infra`.
- The host applies every module's migrations as it starts, in every environment, so a deploy needs no separate step. Several instances starting at once are safe: `MigrateAsync` locks the `DbContext`'s history table (EF Core 9 and later), so one instance migrates and the others find nothing pending. Each migration must let the previous release keep running during a rolling deploy (add columns nullable, rename or drop over two releases) and must not lock a big table for long, and the app's database login may change the schema. Moving to a deployment step later (a migration bundle per `DbContext`) removes the `AddMigration` calls and changes no `DbContext`.
- Mappers sit in `Infra/Api`, not in `Contracts/`, because a future Contracts project may not reference Core.
- Checked by `ModuleLayoutTests` (with the steps to add a module), `DependencyTests`, `DataOwnershipTests`, `CoreTests`, `InfraTests`, `ModuleEntryPointTests` and `NamingTests` in `api/tests/Architecture.Tests`.
