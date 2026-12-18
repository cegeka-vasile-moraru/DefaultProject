# Transactions within a module, integration events between modules

Inside a module, one use case is one transaction: the handler makes every change the module needs, calling domain code directly, and commits once, even when several aggregates change. Modules use no domain events for their own internal reactions. Communication between modules stays eventually consistent, through integration events declared in the owning module's Contracts and sent through the Wolverine Outbox in the same transaction as the write. We chose this for consistency: in a modular monolith a module is one database schema, so a transaction across its aggregates is cheap, and nothing inside a module can ever be seen half-updated.

## Considered options

- **Domain events handled asynchronously through Wolverine's durable local queues** (the first scaffold did this: `BookingConfirmed` cascaded to a handler in the same module). Dropped: each reaction ran later, in its own transaction, so a module could be observed between the two.
- **Domain events dispatched in-process before `SaveChanges`**: would also keep one transaction. Not chosen for now: it adds indirection between a use case and its effects that the modules don't need yet.
- **One aggregate per transaction** (the DDD research finding on the "Research DDD aggregate & consistency-boundary patterns" ticket, #12). Kept, but only at the module boundary, not between aggregates of the same module.

## Consequences

- Invariants that span aggregates in the same module can be enforced in one transaction. "Decide Booking aggregate boundaries" (#14) no longer has to trade such an invariant for eventual consistency inside Booking.
- Larger transactions lock more rows. Watch contention on busy aggregates (for example a Specialist's TimeSlots).
- Nothing sends a message until the first integration event between modules, so the Outbox and durable queues set up by ADR-0003 are untested until then. That first event is also the trigger to split out the module's Contracts project.
- Layout and rules: `docs/architecture/module-structure.md`.
