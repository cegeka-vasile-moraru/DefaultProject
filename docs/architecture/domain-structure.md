# Domain structure

How a module's `Core/Domain/` is organized. Modeled on the Meetings module of
[kgrzybek/modular-monolith-with-ddd](https://github.com/kgrzybek/modular-monolith-with-ddd/tree/master/src/Modules/Meetings/Domain)
(MIT), without its domain events, and with rules that return errors instead of throwing (ADR-0004,
ADR-0005). `DomainStructureTests` checks this file.

## Layout

One folder per aggregate, named in the plural: the root's name plus `s`. Inside it, everything that
aggregate owns:

```
Booking.Core/Domain/
├── Bookings/                          one aggregate: Booking
│   ├── Booking.cs                     aggregate root: state, behaviour, invariants
│   ├── BookingErrors.cs               every expected failure of the aggregate, with stable codes
│   ├── IBookingRepository.cs          persistence port, implemented in Infra/DAL
│   └── Rules/                         one class per invariant
│       ├── BookingMustEndAfterItStartsRule.cs
│       ├── BookingCannotLastLongerThanEightHoursRule.cs
│       └── BookingCannotStartInThePastRule.cs
├── <Aggregates>/                      the next aggregate, same shape
├── Policies/                          pure decisions over several aggregates (none yet)
└── I<Role>Context.cs                  who is acting, as the domain sees it (none yet)
```

- **Base types come from `BuildingBlocks/DomainModel`** (`Csiusa.DomainModel`):
  - `AggregateRoot`: the root of each aggregate folder derives from it (`Booking : AggregateRoot`), and
    nothing else does. Only a root has a repository.
  - `Entity`: child entities derive from it. Two entities are equal when their type and `Id` match.
  - `ValueObject`: values with no identity derive from it and list their equality components
    (`GetEqualityComponents`). Not used yet.
  - `IBusinessRule` and `BusinessRule.Check`: see Rules below.

  None of them carries domain events.
- **The folder is the aggregate boundary.** Child entities, value objects and enumerations sit beside
  the root; only the root's methods change them. The plural folder also keeps the namespace from
  equalling the root's name (`Csiusa.Booking.Core.Domain.Bookings.Booking`).
- **Constructors are private.** An aggregate is created by a static factory on itself
  (`Booking.Confirm`), or on the aggregate that guards the invariant, through an `internal` factory.
- **Value objects** derive from `ValueObject`, with a private constructor and a static factory
  returning `ErrorOr<T>`.
- **No domain events, no `Events/` folder** (ADR-0004): the handler does all of the module's work in
  one transaction. Other modules hear about it through integration events.

## Rules

Every invariant has a name and a class in its aggregate's `Rules/` folder:

```csharp
internal sealed record BookingCannotStartInThePastRule(DateTimeOffset StartsAt, DateTimeOffset Now) : IBusinessRule
{
    public Error Error => BookingErrors.StartsInThePast;

    public bool IsBroken() => StartsAt < Now;
}
```

- **One `internal sealed record` per invariant**, named for what must hold, ending in `Rule`. Its
  fields are the values it checks; it reads nothing else.
- **Its `Error` is a field of the aggregate's `<Aggregate>Errors` class**, so every code stays in one
  catalog (`Booking.StartsInThePast`).
- **A root method checks its rules first, then changes state:**

  ```csharp
  var rules = BusinessRule.Check(
      new BookingMustEndAfterItStartsRule(startsAt, endsAt),
      new BookingCannotLastLongerThanEightHoursRule(startsAt, endsAt),
      new BookingCannotStartInThePastRule(startsAt, now));

  if (rules.IsError)
  {
      return rules.Errors;
  }
  ```

  `BusinessRule.Check` (`BuildingBlocks/DomainModel`) runs **every** rule and returns all the broken
  ones, so a client gets one 400 listing each failed rule, not only the first. Nothing throws
  (ADR-0005).
- **Time comes in as a value.** A rule that needs the current time takes `Now`. The handler gets it
  from an injected `IDateTimeProvider` (`BuildingBlocks/Time`, `clock.UtcNow`) and passes it into the
  domain. Its implementation reads .NET's `TimeProvider`, so tests can fix the clock. No Core code reads
  `DateTime.UtcNow`, `DateTimeOffset.UtcNow` or `TimeProvider` itself.

`BookingCannotLastLongerThanEightHoursRule` and `BookingCannotStartInThePastRule` are placeholders,
there to show the pattern until the real Booking rules land with the "Decide Booking aggregate
boundaries" ticket (#14).

## Compared with the reference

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
