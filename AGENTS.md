## Agent skills

### Issue tracker

Issues are tracked in GitHub Issues (github.com/cegeka-vasile-moraru/DefaultProject). See `docs/agents/issue-tracker.md`.

### Domain docs

Single-context layout (CONTEXT.md + docs/adr/ at repo root). See `docs/agents/domain.md`.

## Codebase

### Code rules

Changing code under `api/src/`: the rules are the tests in `api/tests/Architecture.Tests`, and the README's "Inside a module" tree shows where each kind of code goes. Each test class's header states its rules and the ADR behind them; `ModuleLayoutTests` lists the steps to add a module. Run them with `dotnet test api/tests/Architecture.Tests` (no Docker needed). A rule change updates its test in the same commit.

### Checks

`scripts/dotnet-ci.sh` runs the .NET checks exactly as CI does: locked restore, format, build, tests, EF model. `scripts/e2e.sh` runs the browser end-to-end tests (`ui/tests/EndToEnd.Tests`): it starts the whole stack from the Aspire AppHost and drives the Angular app with Playwright's Chromium; `dotnet-ci.sh` skips them.
