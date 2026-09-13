# Messaging: Wolverine + RabbitMQ, replacing MediatR

We need an async messaging layer to carry domain Events between contexts (Outbox/Inbox/Saga patterns established by the DDD research on issue #12) plus a replacement for MediatR's in-process command/query dispatch. We're adopting **Wolverine** (JasperFx, MIT) as both the in-process mediator and the message bus, with **RabbitMQ** as the broker.

## Considered options

- **MassTransit** (RabbitMQ or Kafka transport) — mature and well-known, but v9 moves to a commercial per-org license (Massient); v8 stays free only through its security-patch window ending end of 2026. Ruled out to avoid a licensing/migration cliff on a decision meant to be durable.
- **KafkaFlow + Kafka** — free (MIT), actively maintained, but doesn't confirm built-in outbox/inbox/DLQ/retry — would mean hand-rolling the exact patterns issue #12 already committed to.
- **Kafka as the broker** (with either library) — rejected for now: no concrete need for partition-ordered log/replay semantics at this project's current scale. RabbitMQ is the simpler operational bet (no partitions/consumer-group rebalancing/offset management to run), and both brokers are equally free/OSS, so there's no cost trade-off being made.

## Why Wolverine specifically

- MIT license, no commercial tier — unlike MassTransit v9.
- Built-in durable Outbox (EF Core transactional middleware) and Inbox (envelope-id idempotency) satisfy the Outbox/Inbox pattern set from issue #12 without custom code.
- RabbitMQ dead-lettering is on by default; retry is an explicit, one-line policy per exception type — an acceptable trade since custom code there is fine.
- Cascading messages (a handler returns its follow-up event) give a direct mechanism for a consumer to inform the producer of successful processing, without a raw broker ack.
- Replaces MediatR too (`IMessageBus.InvokeAsync` for in-process dispatch), so one library now covers both roles instead of two.

Full capability reference, with cited API shapes: `docs/research/wolverine.md` (`research/wolverine` branch).

## Consequences

- Message contracts are plain .NET types — no Avro, no schema registry. Fine while every consumer stays in .NET; revisit if a non-.NET consumer needs to join.
- Retry policy must be configured explicitly per handler/message type as they're built — it isn't automatic.
- Kafka is deliberately not adopted now. If a concrete replay/log-scale need shows up later, add a Kafka transport alongside Wolverine rather than replacing the library.
- Doesn't resolve the Inbox/Outbox/Events *design* question tracked on issue #16 (still blocked by #15) — this ADR fixes only which library/broker that design will eventually run on.
