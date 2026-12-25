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
The person who books a Service. Anyone signed in becomes one with their first **Booking**.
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

- Where the address of a **Notification** comes from: a **Customer**'s email address belongs with the **Customer** in the Identity module, not with their **Bookings** (ADR-0011), but the access token does not carry it. So how Identity gets it is undecided, and so is how it reaches whoever sends the **Notification**: carried with the **Booking**, looked up when sending, or shared when the **Customer** signs up.
