# Transactions within a module, integration events between modules

Inside a module, one use case is one transaction: the handler makes every change the module needs, calling domain code directly, and commits once, even when several aggregates change. Modules use no domain events. Communication between modules, and outside effects such as email, go through integration events: records in the `BuildingBlocks/IntegrationEvents` project (one folder per publishing module), sent through the Wolverine Outbox in the same transaction as the write and handled later in the consumer's own transaction. We chose this for consistency: in a modular monolith a module is one database schema, so a transaction across its aggregates is cheap, and nothing inside a module can ever be seen half-updated.

## Considered options

- **Domain events handled asynchronously through Wolverine's durable local queues** (the first scaffold did this: `BookingConfirmed` cascaded to a handler in the same module). Dropped: each reaction ran later, in its own transaction, so a module could be observed between the two.
- **Domain events dispatched in-process before `SaveChanges`**: would also keep one transaction. Not chosen for now: it adds indirection between a use case and its effects that the modules don't need yet.
- **Domain events feeding the Outbox, with an Outbox handler raising integration events**: the shape needed when the Outbox is hand-written. Wolverine's Outbox takes integration events directly, so the extra hop adds nothing.
- **Integration events in each module's Contracts project**: a module's Core cannot reference its own Infra, and every consumer would reference every publisher's Contracts. One project of events keeps references one-way (every module to `IntegrationEvents`, never to each other).
- **One aggregate per transaction** (the DDD research finding on the "Research DDD aggregate & consistency-boundary patterns" ticket, #12). Kept, but only at the module boundary, not between aggregates of the same module.

## Consequences

- Invariants that span aggregates in the same module can be enforced in one transaction. "Decide Booking aggregate boundaries" (#14) no longer has to trade such an invariant for eventual consistency inside Booking.
- Larger transactions lock more rows. Watch contention on busy aggregates (for example a Specialist's TimeSlots).
- Every integration event carries a stable `[MessageIdentity]`, so the type can move or be renamed while messages are in flight.
- Outside effects such as email are at-least-once: a crash mid-send repeats the send. Their handlers must tolerate a duplicate.
- Checked by `IntegrationEventTests` (the event rules, and how a handler publishes) and `DomainStructureTests` (no domain events) in `api/tests/Architecture.Tests`. The module layout is ADR-0008.
