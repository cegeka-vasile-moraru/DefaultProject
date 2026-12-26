# Booking

A booking system where Customers reserve a Specialist at an Organization for a Service at a TimeSlot. Modeled generically enough to fit either a hair salon or an auto-mechanic shop without redesign.

## Language

**Organization**:
A business that offers **Services** at one location — a hair salon or an auto-mechanic shop. A chain is one **Organization** per location.
_Avoid_: Workshop, Salon, Shop, Business, Tenant

**Specialist**:
A person who performs **Services** at exactly one **Organization** — a stylist or a mechanic. Someone who works at two is two **Specialists**.
_Avoid_: Stylist, Mechanic, Provider, Staff

**Service**:
An offering of an **Organization**, with one price and one duration whoever performs it — a haircut, an oil change.
_Avoid_: Treatment, Job

**Default Service**:
A **Service** a **Customer** can request without choosing a **Specialist**, in a **WorkWeek** that is not confirmed yet. An **Organization** can have several.

**Availability**:
The hours in one **WorkWeek** when a **Specialist** can be booked.
_Avoid_: Schedule, Working hours, Shift

**WorkWeek**:
One calendar week of an **Organization**, Monday to Sunday, with the **Availability** of all its **Specialists**. The **Organization** confirms it as a whole; until then its hours are a proposal copied from the last confirmed one.
_Avoid_: Week, Calendar, Rota

**Customer**:
The person who books a **Service**, at any number of **Organizations**. Anyone signed in becomes one with their first **Booking**.
_Avoid_: Client, User, Account

**Booking**:
A **Customer**'s reservation of a **Service** at an **Organization** for a **TimeSlot**. It is always in one of four statuses: **Requested**, **Confirmed**, **Declined** or **Cancelled**.
_Avoid_: Appointment, Reservation

**Requested**:
A **Booking** made without a **Specialist**, waiting for the **Organization**.
_Avoid_: Pending, Unassigned

**Confirmed**:
A **Booking** that has its **Specialist** and will take place.
_Avoid_: Accepted, Approved

**Declined**:
A **Requested** **Booking** the **Organization** could not take, or had not answered by its start.
_Avoid_: Rejected, Expired

**Cancelled**:
A **Booking** called off before its start, by the **Customer** or the **Organization**.
_Avoid_: Deleted

**TimeSlot**:
The specific time window a Booking reserves.
_Avoid_: Slot, Window

**Notification**:
A message sent to a Customer about a Booking event — e.g. a confirmation email.
_Avoid_: Message (Email is a delivery channel, not the concept itself)

## Open questions

- How Identity gets a **Customer**'s email address: it belongs with the **Customer** (ADR-0011) and is looked up there when a **Notification** is sent, but the access token does not carry it. To be decided with the way users sign in.
