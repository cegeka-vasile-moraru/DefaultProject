# Integration events

One entry per event in `api/src/BuildingBlocks/IntegrationEvents`. A change that adds an event, a
publisher or a handler updates the entry in the same commit.

Entry template:

````md
## `<module>.<event>`: `<EventType>`

```
<trigger> → <PublishingHandler> (<Module>) → Outbox
  ├─ <HandlerA> (<Module>)
  └─ <HandlerB> (<Module>)
```

- **<Module>**: <what the publishing transaction changed>.
- **<Module>**: <what HandlerA does>; <retry policy, idempotency>.
````

## `booking.confirmed`: `BookingConfirmed`

```
POST /bookings → ConfirmBookingHandler (Booking) → Outbox
  └─ SendBookingConfirmationEmailHandler (Operations)
```

- **Booking**: the Booking is stored, in the same transaction as the Outbox row.
- **Operations**: emails the Customer a confirmation (logged only until an email provider is
  chosen); retries after 1s, 5s, 30s, then dead-letters; a crash mid-send can send it twice.
