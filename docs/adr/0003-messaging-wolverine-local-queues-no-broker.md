# Messaging: Wolverine on durable local queues, no message broker (for now)

We need an async messaging layer to carry domain Events between contexts (Outbox/Inbox/Saga patterns established by the DDD research on issue #12) plus a replacement for MediatR's in-process command/query dispatch. We're adopting **Wolverine** (JasperFx, MIT) as both the in-process mediator and the message bus, running on its **local queues with no external broker**: every module that exchanges Events (Identity, Booking, Operations) lives in the single `/api` process, so a broker adds infrastructure without adding reach. Moving to a broker later is mostly configuration (add a transport and routing rules), not a change to handler code.

## Considered options

- **Wolverine + RabbitMQ** (the previous ADR-0002) — dropped before any code was written: no current consumer lives outside the `/api` process, so a broker would only add an Aspire resource, a deployed service and its operations with nothing to show for it yet.
- **MassTransit** (RabbitMQ or Kafka transport) — mature and well-known, but v9 moves to a commercial per-org license (Massient); v8 stays free only through its security-patch window ending end of 2026. Ruled out to avoid a licensing/migration cliff.
- **KafkaFlow + Kafka** — free (MIT), but doesn't confirm built-in outbox/inbox/DLQ/retry, so it would mean hand-rolling the patterns issue #12 committed to.

## Why Wolverine specifically

- MIT license, no commercial tier.
- Built-in durable Outbox (EF Core transactional middleware) and Inbox (envelope-id idempotency) satisfy the issue #12 pattern set without custom code, with or without a broker.
- Cascading messages (a handler returns its follow-up event) let a consumer inform the producer of successful processing.
- Replaces MediatR (`IMessageBus.InvokeAsync`), so one library covers both roles.

Full capability reference: [wolverine.md](https://github.com/cegeka-vasile-moraru/DefaultProject/blob/research/wolverine/docs/research/wolverine.md), on the `research/wolverine` branch.

## Consequences

- **Local queues must be durable.** Wolverine's local queues are in-memory by default, which loses in-flight messages on a crash or restart. Turn on `opts.Policies.UseDurableLocalQueues()` (with `AutoApplyTransactions()` and the Postgres/EF Core envelope storage) so local messages are persisted until handled — otherwise the Outbox/Inbox guarantee silently disappears.
- **Events only reach handlers in the same process.** The BFF and any future separately deployed service cannot consume these Events. The first consumer outside `/api` is the trigger to add a broker.
- **Adding a broker later** means adding the transport and explicit routing (`opts.PublishMessage<T>().To...()`, or `DisableConventionalLocalRouting()`), because Wolverine routes to a local handler by convention whenever one exists. Handler code stays as it is.
- No broker resource in the Aspire AppHost and no broker in the deployed environments, which simplifies "Decide CD/deploy pipeline" (#9).
- Message contracts are plain .NET types — no schema registry. Fine while every consumer is .NET.
- Retry policy must be configured explicitly per handler/message type as they're built.
- Doesn't resolve the Inbox/Outbox/Events *design* question tracked on issue #16 — this ADR fixes only which library and transport that design runs on.
