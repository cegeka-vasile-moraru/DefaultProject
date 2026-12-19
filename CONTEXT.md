# Booking

A booking system where Customers reserve a Specialist at a Workshop for a Service at a TimeSlot. Modeled generically enough to fit either a hair salon or an auto-mechanic shop without redesign.

## Language

**Workshop**:
The business offering services — a hair salon or an auto-mechanic shop.
_Avoid_: Salon, Shop, Business

**Specialist**:
The person who performs a Service at a Workshop — a stylist or a mechanic.
_Avoid_: Stylist, Mechanic, Provider, Staff

**Service**:
A specific offering a Specialist performs — a haircut, an oil change.
_Avoid_: Treatment, Job

**Customer**:
The person who books a Service.
_Avoid_: Client, User, Account

**Booking**:
A Customer's reservation of a Specialist for a Service at a TimeSlot.
_Avoid_: Appointment, Reservation

**TimeSlot**:
The specific time window a Booking reserves.
_Avoid_: Slot, Window

**Notification**:
A message sent to a Customer about a Booking event — e.g. a confirmation email.
_Avoid_: Message (Email is a delivery channel, not the concept itself)

## Open questions

- Whether a Customer's authenticated identity (established via OAuth) belongs to the same aggregate as their Bookings, or is a separate aggregate/context, and whether "sign up → confirm Booking → send Notification" is transactionally or eventually consistent across that boundary. Deliberately left unresolved here — tracked by the "DDD/Clean Architecture & event boundaries" wayfinder map.
- Where the address of a **Notification** comes from: a **Customer**'s email address belongs with their sign-in identity, not with their **Bookings**, so how it reaches whoever sends the **Notification** is undecided: carried with the **Booking**, looked up when sending, or shared when the **Customer** signs up.
