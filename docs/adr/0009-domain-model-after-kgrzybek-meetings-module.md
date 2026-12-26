# Domain model after kgrzybek's Meetings module, without domain events, with rules that return errors

A module's domain model follows the Meetings module of [kgrzybek/modular-monolith-with-ddd](https://github.com/kgrzybek/modular-monolith-with-ddd/tree/master/src/Modules/Meetings/Domain) (MIT): one folder per aggregate, one class per invariant; base types (`AggregateRoot`, `Entity`, `ValueObject`, `IBusinessRule`) from `BuildingBlocks/DomainModel`; private constructors and static factories. It departs from the reference where ADR-0004 and ADR-0005 decided otherwise:

| Reference | Here |
|---|---|
| `Domain` project, folder per aggregate, plural | the feature folder in Core, plural, shared with the use cases; a `<Module>.Domain` project, laid out as in the reference, once Core splits (ADR-0008) |
| private constructor, static factory, parent aggregate as factory | same |
| `Entity, IAggregateRoot`, with domain events | `AggregateRoot : Entity`, without events |
| `ValueObject` base class | same |
| `MeetingId : TypedIdValueBase` | plain `Guid` for now; a `readonly record struct BookingId(Guid Value)` with an EF value converter once several ids flow through one method |
| `Rules/` classes; `CheckRule` **throws** on the first broken rule | same folder, records; `BusinessRule.Check` **returns** every broken rule as `ErrorOr` errors |
| `Events/` domain events | none (ADR-0004) |
| `Policies/` | same idea, beside the root, no `Policies/` folder |
| `IMemberContext` (current user) | same idea, `I<Role>Context` in the feature folder that needs it, implemented in Infra from the auth token; none yet, because the Customer comes in with the command (ADR-0011) |
| `SharedKernel/SystemClock` (static, settable) | injected `IDateTimeProvider` (`BuildingBlocks/Time`); no static state, and specific names, not `SharedKernel` |

## Consequences

- `BusinessRule.Check` runs every rule and returns all the broken ones, so a client gets one 400 listing each failed rule, not only the first.
- The plural folder is the aggregate boundary, and keeps the namespace from equalling the root's name (`Csiusa.Booking.Domain.Bookings.Booking`).
- Checked by `DomainStructureTests` (the aggregate folder, `Rules/` and the shape of a rule), `CoreTests` (no layer folders), `ExpectedFailureTests` and `DependencyTests` in `api/tests/Architecture.Tests`.
