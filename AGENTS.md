## Agent skills

### Issue tracker

Issues are tracked in GitHub Issues (github.com/cegeka-vasile-moraru/DefaultProject). See `docs/agents/issue-tracker.md`.

### Domain docs

Single-context layout (CONTEXT.md + docs/adr/ at repo root). See `docs/agents/domain.md`.

## Codebase

### Module structure

Changing code under `api/src/` or a doc in `docs/architecture/`: read `docs/architecture/module-structure.md` first. It says which project and folder each kind of code belongs in. `api/tests/Architecture.Tests` checks those docs: a rule change updates its test.

### Checks

`scripts/dotnet-ci.sh` runs the .NET checks exactly as CI does: locked restore, format, build, tests, EF model. `scripts/smoke.sh` runs the stack in containers and books through it. `scripts/e2e.sh` runs the browser end-to-end tests (`ui/tests/EndToEnd.Tests`): it starts the whole stack from the Aspire AppHost and drives the Angular app with Playwright's Chromium; `dotnet-ci.sh` skips them.
