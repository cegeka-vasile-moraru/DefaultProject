# Research: Aggregate Boundaries, Inbox/Outbox, Sagas, and the Transaction/Eventual-Consistency Boundary

Research for wayfinder-map issues on the .NET + Angular booking-system domain
(Workshop, Specialist, Service, Customer, Booking, TimeSlot, Identity, Notification).
All claims below are traced to a primary or canonical source with a URL.

---

## 1. Identifying aggregate boundaries in DDD

### Eric Evans' original definition (primary source)

Eric Evans, *Domain-Driven Design: Tackling Complexity in the Heart of Software* (2003), introduces
AGGREGATE as a tactical pattern. Exact definitions (as preserved in the community summary of the book,
cross-checked against Microsoft's own citation of the book — see below):

> "An AGGREGATE is a cluster of associated objects that we treat as a unit for the purpose of data changes."

> "Each AGGREGATE has a root and a boundary. The boundary defines what is inside the AGGREGATE. The root
> is a single, specific ENTITY contained in the AGGREGATE."

> "Invariants, which are consistency rules that must be maintained whenever data changes, will involve
> relationships between members of the AGGREGATE" and "when a change to any object within the AGGREGATE
> boundary is committed, all invariants of the whole AGGREGATE must be satisfied."

> "The root is the only member of the AGGREGATE that outside objects are allowed to hold references to,
> although objects within the boundary may hold references to each other."

Source (summary of the book's AGGREGATE section, cross-checked with the official DDD Reference distributed
by Evans' own company Domain Language):
- https://gist.github.com/danilobatistaqueiroz/f441e6a33e43b8bc47cf00d8eefd254b
- Official (free) DDD Reference PDF landing page (same content, primary source, blocked 403 for automated
  fetch but publicly downloadable by a human browser): https://www.domainlanguage.com/ddd/reference/

Evans also directly addresses cross-aggregate rules and consistency timing (this is the load-bearing quote
for eventual consistency — see §5):

> "Any rule that spans Aggregates will not be expected to be up-to-date at all times. Through event
> processing, batch processing, or other update mechanisms, other dependencies can be resolved within some
> specific time." (Evans, *DDD*, p. 128)

Quoted and attributed directly to Evans by Microsoft's own architecture guidance:
https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/domain-events-design-implementation

**In short: the aggregate boundary is defined by invariants, not by object-graph convenience or by
"things that seem related."** The boundary is drawn around exactly the set of objects that must be
consistent *at the same instant* — everything else is a candidate for a reference-by-id + eventual
consistency relationship.

### Vaughn Vernon's "Effective Aggregate Design" (primary source, three-part essay)

Vernon's essay is the canonical elaboration of Evans' definition into concrete, actionable rules. It
predates and is directly folded into his book *Implementing Domain-Driven Design*. All three parts are
freely available as PDFs from the DDD Community site (dddcommunity.org, hosting the original 2011
publication) and mirrored by Vernon's own consultancy site (kalele.io):

- Part I — Modeling a Single Aggregate: https://dddcommunity.org/wp-content/uploads/files/pdf_articles/Vernon_2011_1.pdf
  (mirror: https://kalele.io/wp-content/uploads/2019/01/DDD_COMMUNITY_ESSAY_AGGREGATES_PART_1.pdf)
- Part II — Making Aggregates Work Together: https://dddcommunity.org/wp-content/uploads/files/pdf_articles/Vernon_2011_2.pdf
  (mirror: https://kalele.io/wp-content/uploads/2019/01/DDD_COMMUNITY_ESSAY_AGGREGATES_PART_2.pdf)
- Part III — Gaining Insight Through Discovery: https://kalele.io/wp-content/uploads/2019/01/DDD_COMMUNITY_ESSAY_AGGREGATES_PART_3.pdf
- Series landing page: https://www.dddcommunity.org/library/vernon_2011/ and https://kalele.io/effective-aggregate-design/

Vernon distills the guidance into four rules (retrieved directly from Part I's PDF text, cross-checked
against a secondary summary at https://www.archi-lab.io/infopages/ddd/aggregate-design-rules-vernon.html):

1. **Model True Invariants in Consistency Boundaries.** Only cluster entities/value objects together
   that must be transactionally consistent with each other *right now*. Corollary: **modify only one
   aggregate instance per transaction.**
2. **Design Small Aggregates.** Prefer a root entity plus a minimal set of attributes/value objects over
   large object graphs. Vernon's own survey (cited in the secondary summary above, p. 357 of *Implementing
   DDD*) found roughly 70% of well-designed aggregates in practice are just a root entity with value-typed
   properties, and most of the remainder have only two or three entities total.
3. **Reference Other Aggregates by Identity, Not Object Reference.** An aggregate should hold the id
   (e.g. a `CustomerId`) of another aggregate it's related to, never a live object reference/navigation
   property to it. This keeps aggregates independently loadable/persistable and prevents accidental
   cross-aggregate modification inside a single transaction.
4. **Use Eventual Consistency Outside the Aggregate Boundary.** If completing a command on one aggregate
   requires a business rule to also run against a different aggregate, that second update should happen via
   a published domain event and an asynchronous (or at least decoupled) handler — not by reaching into the
   other aggregate from within the same transaction.

Direct quote from Part II (as quoted verbatim by Microsoft's engineering guidance, see §5 for full citation
context):

> "Thus, if executing a command on one aggregate instance requires that additional business rules execute
> on one or more aggregates, use eventual consistency [...] There is a practical way to support eventual
> consistency in a DDD model. An aggregate method publishes a domain event that is in time delivered to one
> or more asynchronous subscribers."

Practical framing Vernon gives (and which recurs in nearly every secondary treatment): **these are default
architecture principles, not absolute laws** — a deliberate deviation (e.g. a genuinely large aggregate) is
fine if it's a documented, considered choice rather than an accident of modeling convenience.

---

## 2. The Inbox pattern

Canonical name/shape from Chris Richardson's microservices.io, under the pattern he calls **Idempotent
Consumer** (the pattern most commonly nicknamed "Inbox pattern" or "Transactional Inbox" in blog writeups):
https://microservices.io/patterns/communication-style/idempotent-consumer.html

**Problem it solves:** message brokers/queues generally only guarantee *at-least-once* delivery, so "a
consumer can be invoked repeatedly for the same message." Processing a message twice can corrupt state —
microservices.io's own example: processing an `AccountDebited` event twice would debit the account balance
twice.

**Solution / implementation shape:**
> "Make a consumer idempotent by having it record the IDs of processed messages in the database."

Concretely: a `PROCESSED_MESSAGES` (i.e. inbox) table, with `(subscriberId, messageId)` as a composite
primary key (or just `messageId` if the consumer is single-purpose). On receipt, in the *same local
transaction* as the business-state update, the handler inserts the message's id into that table. Because
the id (or id+subscriber pair) is the primary key, a redelivered message causes the insert to fail on a
uniqueness violation — the handler detects that, rolls back/no-ops, and acknowledges the message as already
handled. This makes an inherently at-least-once channel behave as effectively-once *from the consumer's
point of view*.

A related write-up that uses the explicit name "Transactional Inbox" and frames it as the mirror image of
Outbox (receive-side dedupe/decoupling rather than send-side atomic publish) is SoftwareMill's overview,
useful as a secondary/naming source: https://softwaremill.com/microservices-101/

---

## 3. The Outbox pattern

Canonical source: Chris Richardson, microservices.io, **Transactional Outbox**:
https://microservices.io/patterns/data/transactional-outbox.html

**Problem it solves:**
> "How to atomically update the database and send messages to a message broker?"

A service that both persists a state change and needs to notify the rest of the system about that
change cannot, in general, wrap a database transaction and a message-broker publish in one atomic
distributed transaction (2PC across a DB and a broker is unavailable or impractical with almost all modern
infrastructure).

**Solution / implementation shape:**
> "The service that sends the message first store[s] the message in the database as part of the
> transaction that updates the business entities. A separate process then sends the messages to the
> message broker."

Concretely: an `OUTBOX` table lives in the same database/schema as the aggregate being modified. The
command handler, inside one local ACID transaction, both (a) persists the aggregate's new state and
(b) inserts a row into the outbox table representing the event to publish. Because both writes are in the
same transaction, they are atomic: the event row exists **if and only if** the business update committed.
A separate **Message Relay** process then reads new outbox rows and publishes them to the broker — via
either of two named sub-patterns:
- **Transaction Log Tailing** — tail the database's own commit/replication log (e.g. CDC via Debezium) to
  pick up new outbox rows without polling.
- **Polling Publisher** — periodically poll the outbox table for unpublished rows.

**Guarantee & consequence:** delivery to the broker is still at-least-once (the relay can crash after
publishing but before marking the row as sent), so **consumers of these events must be idempotent** — which
is exactly what the Idempotent Consumer / Inbox pattern (§2) is for. microservices.io explicitly cross-links
Outbox to Saga (Outbox is how a saga step reliably announces "I committed, here's the event that should
trigger the next step") and notes Event Sourcing as an alternative way to solve the same underlying problem.

---

## 4. Saga / process-manager patterns for compensating multi-step flows

Canonical source: Chris Richardson, microservices.io, **Saga**: https://microservices.io/patterns/data/saga.html
(Corroborating secondary source, same shape: Microsoft's Azure Architecture Center, "Saga distributed
transactions pattern," https://learn.microsoft.com/en-us/azure/architecture/patterns/saga)

**Problem it solves:** implementing a business transaction that spans multiple services/aggregates (each
owning its own data) "is not an option" with actual multi-service ACID/2PC transactions — yet the business
process must still reach a consistent end state or be cleanly undone.

**Solution shape:**
> "a sequence of local transactions. Each local transaction updates the database and publishes a message or
> event to trigger the next local transaction in the saga."

**Compensation (the "undo" mechanism):**
> "If a local transaction fails because it violates a business rule then the saga executes a series of
> compensating transactions that undo the changes that were made by the preceding local transactions."

Crucially this is *semantic* undo, not a database rollback — since each prior step already committed (and
may have been observed/acted on by other parties), a compensating transaction is a new, forward-moving
action whose effect cancels the earlier one (e.g. `ReleaseReservedTimeSlot` compensates
`ReserveTimeSlot`; a refund compensates a charge). Compensations must themselves be designed to be safe
under retries/at-least-once delivery (tying back to Inbox/Idempotent Consumer, §2).

**Choreography** (no central coordinator):
> "Each local transaction publishes domain events that trigger local transactions in other services."

Each participant reacts to events from other participants and emits its own — fully decentralized. Cheap to
add for a small number of steps/participants, but the overall flow (including "what compensates what")
is implicit, smeared across every participant's event handlers, and gets hard to audit/reason about as
the number of steps grows.

**Orchestration** (a saga/process manager coordinates):
> "An orchestrator (object) tells the participants what local transactions to execute."

A single component owns the sequencing: it issues commands to each participant, tracks progress/state of
the overall saga, and — on receiving a failure signal from any step — is responsible for issuing the
correct compensating commands to already-completed steps, in the right order. This makes the end-to-end
flow (including compensation logic) explicit and centrally testable/observable, at the cost of a new
component that every participant depends on.

Multiple sources (Temporal's engineering blog, Baeldung) converge on the same practical takeaway found on
microservices.io itself: neither style is strictly better — simple, short flows lean choreography; flows
with many steps, branching failure/compensation logic, or a need for central visibility lean orchestration;
real systems often mix both.

---

## 5. Where the transactional-consistency boundary sits vs. the eventual-consistency boundary

**The rule**, stated explicitly and attributed to its originators by Microsoft's own architecture guidance:

> "Many DDD authors like Eric Evans and Vaughn Vernon advocate the rule that one transaction = one
> aggregate and therefore argue for eventual consistency across aggregates."
> — https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/domain-events-design-implementation
> (section: "Single transaction across aggregates versus eventual consistency across aggregates," in the
> free eBook *.NET Microservices: Architecture for Containerized .NET Applications*)

The same section quotes both authors directly (both quotes reproduced in full in §1 above):
- Evans, *DDD* p.128 — cross-aggregate rules "will not be expected to be up-to-date at all times."
- Vernon, *Effective Aggregate Design Part II* — "if executing a command on one aggregate instance requires
  that additional business rules execute on one or more aggregates, use eventual consistency."

**The reasoning** (not just the rule — why it's this way), synthesized from the same Microsoft source,
which walks through the justification explicitly:

1. **Locking/scalability.** A transaction that spans multiple aggregates must hold locks (or perform
   optimistic-concurrency checks) across every aggregate it touches for the duration of the transaction.
   In a system with concurrent writers, wider/longer-held locks directly reduce throughput. Restricting
   each transaction to one aggregate minimizes lock scope and duration.
2. **The need itself is a design smell.** Microsoft's guidance states this plainly: "If an operation always
   needs an atomic transaction between multiple aggregates, you might ask whether your aggregate should be
   larger or wasn't correctly designed." In other words, a perceived need for cross-aggregate atomicity is
   diagnostic — either the boundary was drawn wrong (it should have been one aggregate, per Vernon Rule 1),
   or the "invariant" isn't actually a hard invariant and eventual consistency is acceptable.
3. **It's a business question, not a technical default.** Evans' and Vernon's point is that *whether* a
   given cross-entity rule needs to be instantaneously true is something only domain experts can answer —
   engineers shouldn't assume synchronous consistency is required just because it's easier to code.
4. **A named counter-position exists and is worth knowing.** Jimmy Bogard (cited in the same Microsoft
   section: https://lostechies.com/jimmybogard/2014/05/13/a-better-domain-events-pattern/) is comfortable
   dispatching domain-event side effects to other aggregates *within the same local transaction/DbContext
   scope*, as long as those other aggregates are pure side effects of the same command against the same
   database — i.e., still one database transaction, not a distributed one across services. This is a
   narrower disagreement about transaction *scope within a single service*, not a rejection of "no
   distributed ACID transaction across services."
5. **Eventual consistency has a cost, which is exactly what §2–§4 exist to pay down.** Once you accept
   eventual consistency between aggregates, you need: (a) a reliable way to get the "aggregate A changed"
   event out of A's local transaction without losing it or duplicating it uncontrollably — the **Outbox**
   pattern (§3); (b) a reliable way for the consumer of that event to apply it exactly-once despite
   at-least-once delivery — the **Inbox/Idempotent Consumer** pattern (§2); and (c) for multi-step
   processes, an explicit way to detect a downstream failure and semantically undo the already-committed
   upstream step(s) — a **Saga** (§4). Microsoft's own guidance says as much directly: eventual consistency
   "requires more complex code in order to detect possible inconsistencies across aggregates and the need
   to implement compensatory actions," and even suggests storing events in a table as part of the original
   transaction (i.e., an outbox) specifically to make later compensation/reconciliation possible.

---

## Applied to this domain

The following is a sketch of *options and considerations*, not a decision — actual aggregate boundaries
and pattern choices belong in separate follow-up tickets, informed by the actual invariants the domain
experts confirm.

Domain vocabulary in play: **Workshop**, **Specialist**, **Service**, **Customer**, **Booking**,
**TimeSlot**, **Identity**, **Notification**.

- **Booking as an aggregate root (strong candidate).** Booking looks like the natural home for the
  invariants that must hold instantaneously: "this Specialist is not double-booked for this TimeSlot,"
  "the Service's duration fits the TimeSlot," "a Customer doesn't hold two overlapping Bookings." Per
  Vernon Rule 1, that's exactly the test for where a boundary belongs. Per Rule 2, it should stay small —
  Booking plus perhaps an embedded TimeSlot value object, not the Specialist's whole calendar.

- **TimeSlot: value object embedded in Booking, or its own aggregate — open question.** If "a slot exists
  and is available" has its own lifecycle independent of any specific Booking (e.g. a Specialist can block
  out slots, slots can be generated ahead of time from a schedule), TimeSlot may deserve to be its own small
  aggregate, with Booking referencing it by id only (Vernon Rule 3) rather than embedding it. If slots only
  ever exist *because* something got booked, it's more likely a value object inside Booking. This is a
  concrete question for the follow-up ticket.

- **Specialist, Service, Workshop, Customer as separate small aggregates.** Each is plausibly its own
  aggregate (or its own entity in a different bounded context), referenced from Booking only by id
  (`SpecialistId`, `ServiceId`, `CustomerId`, possibly `WorkshopId`). Avoiding direct object references
  here is what prevents a "create a Booking" transaction from having to lock the entire Workshop's roster
  or a Specialist's whole schedule (Vernon Rules 2 & 3 together).

- **Identity <-> Booking: a strong candidate for eventual consistency, not one transaction.** Identity
  represents a Customer's OAuth-authenticated account — plausibly backed by an external identity provider,
  and in any case conceptually a different aggregate/bounded context from Booking. Trying to make "Identity
  authenticated" and "Customer/Booking record exists" atomically consistent in one transaction would
  violate "one aggregate per transaction" and may not even be technically possible if the identity data
  lives outside this system's database. The domain-event pattern in §1/§5 (Identity emits an event on
  first authentication; a handler provisions/links the Customer record that Booking later references by
  id) fits this relationship well, and if Identity and Booking end up as genuinely separate
  services/databases, the Outbox pattern (§3) is the natural way to publish that event reliably.

- **Booking confirmation -> Notification: textbook Outbox/domain-event use case.** When a Booking commits,
  it plausibly raises a `BookingConfirmed` domain event; a handler (potentially in a different service)
  sends the confirmation Notification. Writing the Booking row and a `BookingConfirmed` outbox row in one
  local transaction, then relaying it, avoids both failure modes described in §3 ("booking saved, email
  lost" and "email sent, booking rolled back").

- **Notification (and any other Booking/Identity event consumer) as an Inbox/Idempotent-Consumer
  candidate.** Since outbox-relayed (or any broker-delivered) events are at-least-once, whatever consumes
  `BookingConfirmed` (or an Identity-provisioning event) should dedupe via an inbox table keyed by message
  id — otherwise a redelivered event risks a duplicate confirmation email or a duplicate Customer
  provisioning action.

- **A multi-step Booking flow as a Saga candidate.** If creating a Booking eventually involves more than
  one committing step across services — e.g. (1) reserve the TimeSlot, (2) authorize/charge payment,
  (3) send the confirmation Notification — then a failure at step 2 or 3 after step 1 has committed needs a
  compensating action (e.g. releasing the reserved TimeSlot). Whether that's best done via choreography
  (Booking service reacts to a `PaymentFailed` event by releasing the slot) or via an explicit
  orchestrator/process manager sequencing all three steps is exactly the choice §4 describes, and should be
  decided once the real steps and their failure modes (e.g., whether payment is even in scope initially)
  are pinned down in a dedicated ticket.

---

## References (all sources cited above)

- Eric Evans, *Domain-Driven Design* — AGGREGATE definition (summary): https://gist.github.com/danilobatistaqueiroz/f441e6a33e43b8bc47cf00d8eefd254b
- Domain Language (Evans' company) — official free DDD Reference: https://www.domainlanguage.com/ddd/reference/
- Vaughn Vernon, *Effective Aggregate Design*, Part I: https://dddcommunity.org/wp-content/uploads/files/pdf_articles/Vernon_2011_1.pdf
- Vaughn Vernon, *Effective Aggregate Design*, Part II: https://dddcommunity.org/wp-content/uploads/files/pdf_articles/Vernon_2011_2.pdf
- Vaughn Vernon, *Effective Aggregate Design*, Part III: https://kalele.io/wp-content/uploads/2019/01/DDD_COMMUNITY_ESSAY_AGGREGATES_PART_3.pdf
- Series landing pages: https://www.dddcommunity.org/library/vernon_2011/ , https://kalele.io/effective-aggregate-design/
- Secondary summary/cross-check of Vernon's four rules: https://www.archi-lab.io/infopages/ddd/aggregate-design-rules-vernon.html
- Chris Richardson, microservices.io — Transactional Outbox: https://microservices.io/patterns/data/transactional-outbox.html
- Chris Richardson, microservices.io — Idempotent Consumer (Inbox): https://microservices.io/patterns/communication-style/idempotent-consumer.html
- Chris Richardson, microservices.io — Saga: https://microservices.io/patterns/data/saga.html
- SoftwareMill — "Microservices 101: Transactional Outbox and Inbox" (naming/secondary): https://softwaremill.com/microservices-101/
- Microsoft, *.NET Microservices: Architecture for Containerized .NET Applications* — Domain events: design and implementation (aggregate consistency, one-transaction-per-aggregate rule, Evans/Vernon quotes): https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/domain-events-design-implementation
- Microsoft, same eBook — Designing a DDD-oriented microservice: https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/ddd-oriented-microservice
- Microsoft, same eBook — Implementing a microservice domain model with .NET: https://learn.microsoft.com/en-us/dotnet/architecture/microservices/microservice-ddd-cqrs-patterns/net-core-microservice-domain-model
- Jimmy Bogard — "A better domain events pattern" (counter-position on transaction scope): https://lostechies.com/jimmybogard/2014/05/13/a-better-domain-events-pattern/
- Microsoft Azure Architecture Center — Saga design pattern (corroborating source): https://learn.microsoft.com/en-us/azure/architecture/patterns/saga
