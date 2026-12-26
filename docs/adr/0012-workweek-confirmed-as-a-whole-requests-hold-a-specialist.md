# A WorkWeek is confirmed as a whole; before that, a Booking is a request that quietly holds a Specialist

An Organization confirms its hours one week at a time, for all its Specialists in one step. In a confirmed WorkWeek a Customer chooses a Specialist and the Booking is Confirmed immediately. In one that is not confirmed yet, a Customer can only request a Default Service, without choosing a Specialist, so the Organization sees the demand before it commits to hours. This answers "Decide Booking aggregate boundaries" (#14).

A request has to fit the proposed hours, which are copied from the last confirmed WorkWeek: it takes a free Specialist who performs the Service and holds them. The Customer is not told who, because it can still change. Confirming the WorkWeek confirms the requests that still fit, moves the others to another free Specialist where it can, oldest first, and leaves the rest for the Organization to assign or decline.

Organization, Service, Specialist, WorkWeek and Booking are separate aggregates in the Booking module that refer to each other by id. The rule that spans them, a Specialist never has two Bookings at once, is enforced in one transaction (ADR-0004) that first locks the WorkWeek's row. Bookings of one Organization in one week are therefore handled one at a time, and the second of two people who want the same time gets a 409.

## Considered options

- **Each Specialist's week confirmed separately**: a week could then be half confirmed, and whether a Customer must choose a Specialist would depend on who had confirmed so far.
- **A request that holds nobody**: simpler, but any number of Customers could request the same time, and most would be declined later.
- **Choosing a Specialist for the Customer in a confirmed WorkWeek**: not the rule. The hours are known by then, so the Customer chooses. Since then an Organization can decide not to show its Specialists: there the Customer never chooses one, and a Booking in a confirmed WorkWeek is Confirmed with whoever is free and has the fewest Bookings that week.
- **Specialist and their Bookings as one aggregate**: would guard the overlap without a lock on the WorkWeek, but loads and saves every Booking of the Specialist to add one, and moving a Booking between Specialists would change two aggregates anyway.
- **Only a database constraint against overlaps**: it is there as a safety net, but it fails at commit, which is a 500 (ADR-0005), so the use case checks first.

## Consequences

- A new Organization takes no requests until the hours of its first WorkWeek are entered.
- Taking hours away in a confirmed WorkWeek cancels the Bookings in them. The Organization is shown which ones first, and can move them to another Specialist.
- A Service's price and duration never change once it exists. A new price is a new Service and the old one becomes inactive, so a Booking needs only the Service's id.
- An Organization reads and changes the Bookings its Customers made, under `/organizations/{organizationId}/manage`. This narrows ADR-0011, where reading a Booking always takes the caller's `CustomerId`: that still holds everywhere else.
- Until roles exist, any signed-in user can manage any Organization. The `/manage` addresses need their own policy before the first deployment, as the admin tools do (ADR-0008).
