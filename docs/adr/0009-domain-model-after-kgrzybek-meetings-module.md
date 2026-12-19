# Domain model after kgrzybek's Meetings module, without domain events, with rules that return errors

A module's `Core/Domain/` follows the Meetings module of [kgrzybek/modular-monolith-with-ddd](https://github.com/kgrzybek/modular-monolith-with-ddd/tree/master/src/Modules/Meetings/Domain) (MIT): one folder per aggregate, named in the plural (`Bookings/`), holding the aggregate root, its `<Aggregate>Errors`, its repository interface and a `Rules/` folder with one class per invariant; base types (`AggregateRoot`, `Entity`, `ValueObject`, `IBusinessRule`) from `BuildingBlocks/DomainModel`; private constructors and static factories. It departs from the reference where ADR-0004 and ADR-0005 decided otherwise:

| Reference | Here |
|---|---|
| folder per aggregate, plural | same |
| private constructor, static factory, parent aggregate as factory | same |
| `Entity, IAggregateRoot`, with domain events | `AggregateRoot : Entity`, without events |
| `ValueObject` base class | same |
| `MeetingId : TypedIdValueBase` | plain `Guid` for now; a `readonly record struct BookingId(Guid Value)` with an EF value converter once several ids flow through one method |
| `Rules/` classes; `CheckRule` **throws** on the first broken rule | `Rules/` records; `BusinessRule.Check` **returns** every broken rule as `ErrorOr` errors |
| `Events/` domain events | none (ADR-0004) |
| `Policies/` | same |
| `IMemberContext` (current user) | same idea, `I<Role>Context` in `Domain/`, implemented in Infra from the auth token |
| `SharedKernel/SystemClock` (static, settable) | injected `IDateTimeProvider` (`BuildingBlocks/Time`); no static state, and specific names, not `SharedKernel` |

## Consequences

- `BusinessRule.Check` runs every rule and returns all the broken ones, so a client gets one 400 listing each failed rule, not only the first.
- The plural folder is the aggregate boundary, and keeps the namespace from equalling the root's name (`Csiusa.Booking.Core.Domain.Bookings.Booking`).
- Checked by `DomainStructureTests` (the layout and the shape of a rule), `ExpectedFailureTests` and `DependencyTests` in `api/tests/Architecture.Tests`.
