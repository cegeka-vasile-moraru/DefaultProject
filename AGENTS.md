## Agent skills

### Issue tracker

Issues are tracked in GitHub Issues (github.com/cegeka-vasile-moraru/DefaultProject). See `docs/agents/issue-tracker.md`.

### Triage labels

Default triage labels (`needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, `wontfix`). See `docs/agents/triage-labels.md`.

### Domain docs

Single-context layout (`GLOSSARY.md` + `docs/adr/` at repo root). See `docs/agents/domain.md`.

## Codebase

### Writing code

Before writing, read the nearest analogue (the same kind of code elsewhere; in the API, the Booking module) and match its shape. A new pattern needs a reason the analogue can't serve.

Types start `internal sealed`; widen one only when another assembly needs it. Wolverine's generated handler code is another assembly: it constructs each handler dependency, so the class implementing a Core interface is `public`.

Analyzer errors are fixed in the code. Switching a rule off (in `.editorconfig`, with a one-line why) or loosening `Directory.Build.props` needs the user's OK.

Settings are a typed options class per configuration section, registered with `AddOptions<T>().Bind(...)`, validated (`.ValidateDataAnnotations()` or `.Validate(...)`) and `.ValidateOnStart()` in the module's `Add<Module>Infra` (the host's own in `api/src/Api/`), and read through `IOptions<T>`.

### Code rules

Changing code under `api/src/`: the rules are the tests in `api/tests/Architecture.Tests`, and the README's "Inside a module" tree shows where each kind of code goes. Each test class's header states its rules and the ADR behind them; `ModuleLayoutTests` lists the steps to add a module. Run them with `dotnet test api/tests/Architecture.Tests` (no Docker needed). A rule change updates its test in the same commit.

### Checks

`scripts/dotnet-ci.sh` runs the .NET checks exactly as CI does: locked restore, format, build, tests, EF model. `scripts/e2e.sh` runs the browser end-to-end tests (`ui/tests/EndToEnd.Tests`): it starts the whole stack from the Aspire AppHost and drives the Angular app with Playwright's Chromium; `dotnet-ci.sh` skips them.
