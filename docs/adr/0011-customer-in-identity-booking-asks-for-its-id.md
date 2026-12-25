# The Customer lives in Identity; Booking asks for its id and keeps only that

A Customer is an aggregate of the Identity module, separate from a Booking. It holds the ways its person signs in, each by the token's `sub` claim, and later the email address. Booking stores a `CustomerId` and nothing else about the Customer. This answers "Decide Identity<->Booking boundary & consistency model" (#15).

Confirming a Booking takes two transactions, then an event:

1. The endpoint asks Identity, through `ICustomerDirectory` in `Identity.Contracts`, for the `CustomerId` of the signed-in user. Identity creates the Customer if there is none, and commits.
2. Booking stores the Booking, with `booking.confirmed` in the Outbox, and commits. The user has their confirmation.
3. Operations sends the Notification later. If that fails it retries, and the Booking stands: nothing is compensated.

If step 2 fails, a Customer without Bookings remains. That breaks no rule, and the next attempt finds the same Customer.

## Considered options

- **The Customer in Booking**: less to build, since Identity had no database and no module called another. Rejected: Booking's rules use nothing but the id, and Operations would have to ask Booking for an email address.
- **Identity and Booking in one transaction**: would need one module to write the other's tables, against ADR-0008, to prevent only the harmless leftover above.
- **An event from Identity when someone signs up**: Booking needs the id while the user waits, and the event might not have arrived.
- **A Customer for everyone who signs in**: rejected, because admins and Specialists sign in too. A Customer is created when a user first confirms a Booking.
- **`ICustomerContext` in Booking.Core, implemented from the token** (the plan in ADR-0009): not needed. The command carries the `CustomerId`, so a handler also runs without a web request.

## Consequences

- No request names a Customer, and reading a Booking always takes the caller's `CustomerId`. Someone else's Booking is a 404, like one that does not exist.
- A unique index allows one Customer per `sub`. Of two parallel first requests, the second is refused by it and finds the first one's Customer.
- Someone who signs up with a password and later uses Google has two `sub` values, and so two Customers. The table already allows several per Customer. Connecting them must have the user sign in to both: matching on the email address could give one person another's account.
- The access token does not carry the email address, so how Identity gets it is still open (`GLOSSARY.md`).
