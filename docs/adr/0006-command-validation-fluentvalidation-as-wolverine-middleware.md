# Command validation with FluentValidation, run as Wolverine middleware returning ErrorOr

Each command that needs input checks gets a FluentValidation validator, `<Command>Validator`. A Wolverine handler policy in `BuildingBlocks/Validation` (`opts.UseCommandValidation()`) puts one middleware in front of every handler whose command has a registered validator, the way a MediatR pipeline behavior wraps a request handler. The middleware runs all of the command's validators before the transaction opens. On failure it stops the chain and hands the caller an `ErrorOr` of `Error.Validation` errors keyed by field path, through the same path a handler's own `ErrorOr` takes. The handler never runs, nothing is saved or published, and the endpoint's `ToProblem()` turns the errors into a 400 `ValidationProblem`. Every error response, expected or not, is an RFC 9457 ProblemDetails, set up once in the host. We chose this so input checks live in one declarative, testable place per command and never reach a handler, while expected failures stay values, as ADR-0005 decided.

## Considered options

- **The `WolverineFx.FluentValidation` package**: same validators, but on failure it throws `ValidationException`. Rejected: an expected failure becomes an exception again (ADR-0005), and the host would need an exception filter that knows it.
- **Endpoint filters validating request DTOs**: validation stays in Infra, so a command sent from anywhere other than that endpoint skips it, and the rules sit far from the use case.
- **Validation inside each handler**: no new package, but every handler repeats the same plumbing, and a check is easy to forget.
- **Wolverine's own `Validate` methods returning `HandlerContinuation`**: built in, but they can't hand a result back to `InvokeAsync<T>` without the internals this middleware wraps, and each command would write its checks imperatively.

## Consequences

- Core may reference `FluentValidation` besides Wolverine and ErrorOr. It has no dependency of its own and no ASP.NET Core; its DI extensions package is not used: `Add<Module>Core` registers each validator by name.
- A validated command's handler must return an `ErrorOr` first, so the validation errors fit its result. The host refuses to start otherwise.
- Like any returned `ErrorOr`, a validation failure reaches only a caller using `InvokeAsync<T>` with the exact result type. Sent any other way, it vanishes silently. Wolverine keeps the expected response type internal, so the middleware can't detect this.
- Validators check input shape only. Business rules stay in the domain as named rules.
- Checked by `CommandValidationTests`, `ModuleEntryPointTests` (validators registered) and `DependencyTests` (who references `BuildingBlocks/Validation`) in `api/tests/Architecture.Tests`.
