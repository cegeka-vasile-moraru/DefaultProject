# Research: Wolverine Capability Reference

Practical reference for building with Wolverine (JasperFx) as the in-process mediator and
RabbitMQ-backed messaging layer, replacing MediatR. Docs canonically live at wolverinefx.net
(wolverinefx.io mirrors the same content); current as of the "Critter Stack 2026" wave
(Wolverine 6 in progress) — Sticky Handlers below is a 3.0+ feature.

## 1. As a Mediator replacement

**Handler discovery is convention-based, no marker interface.** A handler is any public class
named `*Handler`/`*Consumer` with a public method named `Handle`/`Consume` (sync or async,
instance or static); the first parameter is the message, later parameters are injected services,
`Envelope`, `IMessageContext`, or `CancellationToken`. Wolverine explicitly calls out the absence
of a required `IHandler<T>` interface and code-generates the adapter at startup instead of using
reflection or DI-resolved generic handlers (source: https://wolverinefx.net/guide/handlers/):

```csharp
public static class ExampleHandler
{
    public static void Handle(Message1 message) { }
}
```

**`IMessageBus`** is the scoped entry point for dispatch, in-process or out
(source: https://wolverinefx.net/guide/messaging/message-bus):

```csharp
await bus.InvokeAsync(new DebitAccount(1111, 100));              // execute now, wait for completion
var status = await bus.InvokeAsync<AccountStatus>(new DebitAccount(1111, 250)); // request/reply
await bus.SendAsync(new DebitAccount(1111, 250));                 // requires >=1 subscriber
await bus.PublishAsync(new DebitAccount(1111, 300));              // fire-and-forget, no subscriber required
await bus.ScheduleAsync(new DebitAccount(1111, 100), DateTimeOffset.UtcNow.AddDays(1));
```

`IMessageContext` is the same surface handed to a handler mid-execution (extends `IMessageBus`)
so it can publish/schedule without re-resolving a bus (same source).

**Structural difference from MediatR:** no `IRequest<T>`/`IRequestHandler<T,TResponse>` pair to
implement — a handler is a plain method, and `InvokeAsync<T>` (not `IMediator.Send`) both runs a
handler locally and, wherever routing sends the message (see §5), can equally invoke it on a
remote node with the same call (source: https://wolverinefx.io/tutorials/mediator). For
pure-mediator usage with no background messaging infrastructure:
`opts.Durability.Mode = DurabilityMode.MediatorOnly;` (same source).

**Official migration path exists**: "Wolverine for MediatR Users"
(https://wolverinefx.net/introduction/from-mediatr) plus a `Wolverine.Shims.MediatR`
compatibility namespace shipped in core Wolverine — verified against source on `main`
(commits `fcff46e3` "Add handler discovery of MediatR shim interfaces" and `d5166be2`;
source: https://github.com/JasperFx/wolverine/tree/main/src/Wolverine/Shims/MediatR):

```csharp
namespace Wolverine.Shims.MediatR;
public interface IRequest<out T> { }
public interface IRequestHandler<in TRequest, TResponse> : IWolverineHandler where TRequest : IRequest<TResponse>
{
    Task<TResponse> Handle(TRequest request, CancellationToken cancellationToken);
}
```

Migration is: swap `using MediatR;` → `using Wolverine.Shims.MediatR;`, replace
`IMediator.Send()` with `IMessageBus.InvokeAsync()`, drop the MediatR package
(source: https://github.com/JasperFx/wolverine/blob/main/docs/guide/migrating-to-wolverine.md).
This shim layer is the one place Wolverine uses a marker interface (`IWolverineHandler`) — only to
keep old MediatR-shaped code compiling during migration; native handlers use none.
`INotificationHandler<T>` has no direct equivalent — use a normal handler on a local queue instead
(same source).

## 2. Durable Inbox/Outbox

"Durable" means outgoing/incoming messages are persisted as rows in your application database *in
the same local transaction* as the business write; a background `DurabilityAgent` relays
persisted-but-unsent messages and recovers in-flight ones after a crash/restart
(source: https://github.com/JasperFx/wolverine/blob/main/docs/guide/durability/index.md). Storage
backends: **PostgreSQL, SQL Server, MySQL, SQLite, Oracle, RavenDb, CosmosDB**; application
persistence integrations: **Marten, Polecat, Entity Framework Core** (same source).

EF Core transactional outbox — register the DbContext for envelope storage, then either let
Wolverine auto-apply the transaction/outbox middleware to any handler that takes a DbContext, or
opt individual handlers in/out explicitly
(source: https://wolverinefx.net/guide/durability/efcore/transactional-middleware):

```csharp
// inside builder.UseWolverine(opts => { ... }) — auto-apply, no per-handler attribute needed
opts.Services.AddDbContextWithWolverineIntegration<SampleDbContext>(x => x.UseSqlServer(cs));
opts.Policies.AutoApplyTransactions();
```

If auto-apply is off, add `[Transactional]` per handler instead (`[NonTransactional]` opts a
handler back out when auto-apply *is* on):

```csharp
[Transactional]
public static ItemCreated Handle(CreateItemCommand command, ItemsDbContext db)
{
    var item = new Item { Name = command.Name };
    db.Items.Add(item);
    return new ItemCreated { Id = item.Id }; // cascaded + outboxed atomically with SaveChangesAsync
}
```

Outside the handler pipeline (e.g. minimal API endpoints), `IDbContextOutbox<T>` gives the same
guarantee: `outbox.PublishAsync(...)` then `outbox.SaveChangesAndFlushMessagesAsync()`
(source: https://wolverinefx.net/guide/durability/efcore/outbox-and-inbox.html). Marten integrates
via `.IntegrateWithWolverine()` on `AddMarten(...)`
(source: https://wolverinefx.net/guide/durability/sagas.html).

**Idempotent Inbox:** the envelope's message id is the primary key of the incoming-message storage
table; a redelivered envelope (at-least-once brokers, e.g. Rabbit requeue) fails the
insert/is recognized as already-seen and is not reprocessed — exactly-once *effect* on top of
at-least-once delivery. For modular monoliths, `opts.Durability.MessageIdentity =
MessageIdentity.IdAndDestination;` scopes identity to id+destination instead of id alone (source:
https://github.com/JasperFx/wolverine/blob/main/docs/guide/durability/index.md).

## 3. RabbitMQ transport

Package `WolverineFx.RabbitMQ` wraps the official RabbitMQ .NET client. All snippets below:
source https://wolverinefx.net/guide/messaging/transports/rabbitmq/ unless noted.

```csharp
opts.UseRabbitMq(new Uri("amqp://localhost")).AutoProvision();
opts.ListenToRabbitQueue("pongs");
opts.PublishMessage<PingMessage>().ToRabbitExchange("pings");
```

Explicit topology (exchange/queue/binding), auto-provisioned on demand
(source: https://wolverinefx.net/guide/messaging/transports/rabbitmq/object-management):

```csharp
opts.UseRabbitMq(rabbit => rabbit.HostName = "localhost")
    .DeclareExchange("exchange1", ex => ex.BindQueue("queue1", "key1"))
    .AutoProvision();
```

Other options: `UseRabbitMqUsingNamedConnection("name")` (e.g. Aspire), `.AddClusterNode(...)` for
multi-node clusters, `.UseListenerConnectionOnly()`/`.UseSenderConnectionOnly()` to limit a
process to one of the two connections Wolverine opens by default. A named **conventional-routing**
mode also exists — `opts.UseRabbitMq(...).UseConventionalRouting()` auto-declares a fanout
exchange per message type name for publishing and a matching durable queue+binding per known
handler, so you don't hand-declare exchanges/queues for the common case; `ExchangeNameForSending()`
and `QueueNameForListener()` override the naming
(source: https://github.com/JasperFx/wolverine/blob/main/docs/guide/messaging/transports/rabbitmq/conventional-routing.md).

**Request/reply** works transparently over Rabbit through the same `IMessageBus.InvokeAsync<T>()`
from §1 — Wolverine declares system request/reply queues automatically; turn that off with
`DisableSystemRequestReplyQueueDeclaration()` if unneeded.

**Retry/DLQ — built-in vs. explicit:**
- Native Rabbit dead-lettering is **on by default, no config required**: Wolverine declares a
  `wolverine-dead-letter-queue` and adds an `x-dead-letter-exchange` argument to every non-system
  queue it creates; override with `.CustomizeDeadLetterQueueing(new DeadLetterQueue("error-queue"))`
  globally or `.DeadLetterQueueing(...)` per listener
  (source: https://wolverinefx.net/guide/messaging/transports/rabbitmq/deadletterqueues). For
  transports without native DLQ support, Wolverine falls back to its own database-backed
  `wolverine_dead_letters` table (source: https://wolverinefx.net/guide/durability/dead-letter-storage.html).
- Retry/backoff policy is **explicit, not automatic** — with no policy, a message is eventually
  dead-lettered once retries/requeues are exhausted, but you set the actual policy yourself:
```csharp
opts.OnException<SqlException>().RetryWithCooldown(50.Milliseconds(), 100.Milliseconds(), 250.Milliseconds());
opts.OnException<TimeoutException>().MoveToErrorQueue();
opts.OnException<InvalidMessageYouWillNeverBeAbleToProcessException>().Discard();
```
`IMessageBus.InvokeAsync()` (inline execution) auto-applies only the Retry/RetryWithCooldown
policies, never discard/move-to-error-queue
(source: https://wolverinefx.net/guide/handlers/error-handling.html).

## 4. Middleware ("behaviors")

Convention-based, no interface: a plain class with any mix of recognized method names —
`Before`/`BeforeAsync`/`Load`/`LoadAsync`/`Validate`/`ValidateAsync` (before the handler),
`After`/`AfterAsync`/`PostProcess`/`PostProcessAsync` (after), `Finally`/`FinallyAsync` (always, in
a `finally` block) (source: https://wolverinefx.net/guide/handlers/middleware):

```csharp
public class StopwatchMiddleware
{
    private readonly Stopwatch _stopwatch = new();
    public void Before() => _stopwatch.Start();
    public void Finally(ILogger logger, Envelope envelope)
    {
        _stopwatch.Stop();
        logger.LogDebug("Envelope {Id} ran in {Duration}ms", envelope.Id, _stopwatch.ElapsedMilliseconds);
    }
}

opts.Policies.AddMiddleware<StopwatchMiddleware>(chain => chain.MessageType.IsInNamespace("MyApp.Messages.Important"));
// or per-handler: [Middleware(typeof(StopwatchMiddleware))]
```

**vs. `IPipelineBehavior<TRequest,TResponse>`:** MediatR wraps a handler at runtime in nested
delegate calls ("Russian doll"). Wolverine code-generates one composed method per handler at
startup, inlining `before → try { handler } finally { finally-methods }` directly — no runtime
delegate chain — and includes a middleware step only when that message type actually needs it
(e.g. FluentValidation middleware is generated in only when a validator is registered for that
specific message type), whereas MediatR behaviors run for every message unconditionally
(source: https://wolverinefx.net/introduction/from-mediatr). **Ordering:** middleware runs in the
order added to the chain (`chain.Middleware` is an ordered list, manipulable directly, e.g.
`Insert(0, ...)` to front-load one); a `Before` method can short-circuit the rest by returning
`HandlerContinuation.Stop` (source: https://wolverinefx.net/guide/handlers/middleware).

## 5. Event emitting and handlers

**Cascading messages** — a handler stays a pure function and returns the message(s) to publish
instead of injecting a bus; Wolverine calls the equivalent of `IMessageBus.PublishAsync()` on
whatever comes back, with `Respond.ToSender(...)` to reply to the caller instead of broadcasting,
and per-message delay/schedule/header modifiers via `OutgoingMessages` or fluent extensions
(source: https://wolverinefx.net/guide/handlers/cascading.html):

```csharp
public MyResponse Consume(MyMessage message) => new MyResponse();                     // single message
public (GoNorth, GoWest) Consume(MyMessage message) => (new GoNorth(), new GoWest());  // tuple
public static IEnumerable<object> Consume(Incoming incoming)
{
    yield return new Message1().DelayedFor(10.Minutes());
    yield return Respond.ToSender(new Message4());
}
```

**Multiple handlers per message type:** by default Wolverine combines every discovered handler for
a message type into one logical/transactional execution. `MultipleHandlerBehavior.Separated`
instead gives each handler its own independent local queue and retry loop, and automatically fans
a single externally-delivered message (Rabbit, SQS, etc.) out to every separated local queue;
"Sticky Handlers" (3.0+) pin a specific handler type to a specific listening endpoint
(source: https://jeremydmiller.com/2024/03/19/conventional-message-routing-in-wolverine/,
corroborated by https://wolverinefx.net/guide/handlers/sticky.html).

**Local vs. external routing precedence**, evaluated in order
(source: https://wolverinefx.net/guide/messaging/subscriptions.html):
1. message-type forwarding to another type, if configured;
2. an explicit `opts.PublishMessage<T>().To...()` rule — if present, that's the only route used;
3. conventional local-queue routing — if an in-process handler exists for the type, it runs locally;
4. external broker routing conventions (Rabbit/SQS/etc.) otherwise.

`opts.Policies.DisableConventionalLocalRouting()` turns off step 3 entirely;
`ConventionalLocalRoutingIsAdditive()` makes local dispatch happen *alongside* an external route
rather than instead of it (same source).

## 6. Sagas and licensing

**Sagas** are plain classes inheriting `Saga`, persisted between messages; a `Start`/`StartAsync`
method (often static, can return a tuple of the saga plus cascaded messages) creates the instance,
`Handle`/`HandleAsync` applies subsequent messages, `MarkCompleted()` deletes the saga row, and an
optional static `NotFound()` handles a message arriving for an already-completed/absent saga
(source: https://wolverinefx.net/guide/durability/sagas.html):

```csharp
public class Order : Saga
{
    public string? Id { get; set; }
    public static (Order, OrderTimeout) Start(StartOrder order, ILogger<Order> logger)
        => (new Order { Id = order.OrderId }, new OrderTimeout(order.OrderId));
    public void Handle(CompleteOrder complete) => MarkCompleted();
}
```
Persistence is registered through whichever store backs your app — e.g. Marten via
`AddMarten(...).IntegrateWithWolverine()` — or an EF Core/SQL Server equivalent (same source).

**License:** MIT, confirmed directly against the GitHub API (`repos/JasperFx/wolverine/license` →
`MIT`; source: https://github.com/JasperFx/wolverine/blob/main/LICENSE). Core "Critter Stack"
libraries (Wolverine, Marten, Polecat, Weasel, Alba) remain open source. JasperFx has introduced
separate, optional paid companion products alongside the free stack — **CritterWatch**, an
observability/ops dashboard (usable read-only on NuGet without a license, paid tiers unlock full
features), and a paid "AI Skills" subscription — but these are distinct add-on products, not a
license gate on Wolverine itself (source: https://jeremydmiller.com/2026/04/29/critter-stack-2026/,
corroborated by https://jasperfx.net/our-products/). Unlike MassTransit's v9 shift to a commercial
license for its core library, Wolverine's core messaging/mediator library has not gone commercial
as of this writing (Sept 2026).
