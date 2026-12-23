# Expected failures as values with ErrorOr; DTO mapping with Mapperly

Use cases return their expected failures (validation, not found, conflict) as `ErrorOr<T>` values instead of throwing, and endpoints turn them into ProblemDetails responses through one shared mapping in `BuildingBlocks/Http`. A command handler an endpoint invokes returns `(ErrorOr<…>, IntegrationEvent?)`: the endpoint asks Wolverine for the `ErrorOr` with `InvokeAsync<ErrorOr<…>>`, so it comes back to the caller rather than being published, and on failure the event is `null` and nothing goes out. Integration event handlers keep throwing so Wolverine's retries and dead-lettering still apply. DTOs are mapped with Mapperly, a source generator, kept in each module's Infra. We chose this so a business rule broken by a client is a 400/404/409 with a stable error code, not a 500, and so a mapping that forgets a field fails the build rather than a request.

## Considered options

- **Keep exceptions for expected failures** (what the scaffold did: `Booking.Confirm` threw `ArgumentException`, which became a 500). Rejected: the failure is invisible in the signature, and turning exceptions into the right status needs a catch-all filter that knows every exception type.
- **Wolverine's own `Validate`/`Before` methods returning `HandlerContinuation` or `ProblemDetails`**: still the right place for checks that need no domain logic. They can't carry a failure out of the domain itself, and `ProblemDetails` from `Validate` needs Wolverine.Http, which the minimal-API endpoints don't use.
- **OneOf** (one type per failure, exhaustive `Match`): more type safety, but every use case would spell out its failure types, and there is no shared mapping to HTTP. ErrorOr's single `Error` with an `ErrorType` keeps signatures short and the mapping in one place.
- **FluentResults, CSharpFunctionalExtensions, LanguageExt**: richer, heavier APIs than these modules need.
- **AutoMapper** for DTOs: maps by reflection at runtime, so a missing field shows up only when the code runs, and it needs a commercial licence since v15. **Hand-written `From` methods** (the scaffold's `BookingResponse.From`) cost nothing, but the compiler does not notice a new field left unmapped.

## Consequences

- Core may reference `ErrorOr` besides Wolverine (and FluentValidation, ADR-0006). It is a plain value type; Core still has no EF Core and no ASP.NET Core.
- A handler must check for errors before adding anything to a repository: Wolverine's transaction middleware calls `SaveChanges` whenever the handler returns.
- Failures detected only at commit (a duplicate key) still throw and become a 500. Turning one into a 409 needs an explicit check in the use case first.
- Mapperly's unmapped-member diagnostics are warnings, and `TreatWarningsAsErrors` makes them fail the build. Nothing of Mapperly ships at runtime.
- Checked by `ExpectedFailureTests` in `api/tests/Architecture.Tests`; its header also lists the rules no test can see.
