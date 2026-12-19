# Context map

How the modules depend on each other. The domain is one bounded context (`CONTEXT.md`), split into
modules that own their data; this map is the module view of it. `ContextMapTests` checks that it
names every module and every integration event.

```mermaid
flowchart LR
    Identity["<b>Identity</b><br/>accounts of everyone who signs in"]
    Booking["<b>Booking</b><br/>Bookings and their TimeSlots"]
    Operations["<b>Operations</b><br/>Notifications; later the audit log"]

    Booking -- "booking.confirmed<br/>(integration event)" --> Operations
    Identity -. "Customer identity?<br/>open question" .-> Booking
    Identity -. "Customer email address?<br/>open question" .-> Operations
```

Solid: in place. Dotted: needed, not decided yet.

| Upstream | Downstream | Relationship | How | Status |
|---|---|---|---|---|
| Booking | Operations | Published Language: Operations conforms to the event Booking publishes | `booking.confirmed`, through the Outbox ([`integration-events.md`](integration-events.md)) | in place |
| Identity | Booking | who the Customer of a Booking is: same aggregate as their Bookings, or a separate one, and whether sign-up and Booking are consistent in one transaction | Booking stores a `CustomerId` only | open: `CONTEXT.md`, "Open questions" |
| Identity | Operations | where a Notification is sent: the Customer's email address | the email goes to `customer:<id>`, a placeholder | open: an event Identity publishes, a synchronous call through `Identity.Contracts`, or an address carried in the event |

Rules every arrow follows ([`module-structure.md`](module-structure.md)):

- **Between modules, only integration events** (`BuildingBlocks/IntegrationEvents`), or later a
  synchronous call through the upstream module's Contracts. Never another module's tables or Core.
- **An arrow points from the module that owns the fact to the one that reacts to it.** The upstream
  module never knows its consumers.
- **A new integration event or consumer adds an arrow here** in the same commit, as it adds an entry
  in `integration-events.md`.
