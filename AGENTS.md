## Agent skills

### Issue tracker

Issues are tracked in GitHub Issues (github.com/cegeka-vasile-moraru/DefaultProject). See `docs/agents/issue-tracker.md`.

### Triage labels

Default triage labels (`needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, `wontfix`). See `docs/agents/triage-labels.md`.

### Domain docs

Single-context layout (`GLOSSARY.md` + `docs/adr/` at repo root). See `docs/agents/domain.md`.

## Codebase

### Writing code

Before writing, read the nearest analogue (the same kind of code elsewhere; in the API, the Booking module) and match its shape, but not its comments: `CODING_STANDARDS.md` says which ones to write. A new pattern needs a reason the analogue can't serve.

Before a layout change (folders, projects, where a kind of code goes), show the user the target folder tree and get their OK.

Rename and move C# types with Rider's tools when they are connected (`rename_refactoring`, `move_type_to_namespace`; pass `rootFolder`): they update every usage.

Types start `internal sealed`; widen one only when another assembly needs it. Wolverine's generated handler code is another assembly: it constructs each handler dependency, so the class implementing a Core interface is `public`.

Analyzer errors are fixed in the code. Switching a rule off (in `.editorconfig`, with a one-line why) or loosening `Directory.Build.props` needs the user's OK.

Settings are a typed options class per feature, next to the code that reads it. Its `public const string Section` names its configuration section: `<Module>:<Feature>` in a module (`Operations:Email`), `<Feature>` in the host and the BFF (`Auth0`). There is one way to register it, `services.AddValidatedOptions<EmailOptions>(configuration.GetSection(EmailOptions.Section))` from `aspire/ServiceDefaults`, called in the module's `Add<Module>Infra` (the host's own in `api/src/Api/ServiceRegistration/`); it is read through `IOptions<T>`. Every options class has its section in the `appsettings.json` of the app that reads it, with every property listed, so the file shows all the settings there are. A secret, or a value that differs per environment, is left empty there (`"ClientSecret": ""`) and comes from Infisical; only a default that suits every environment is filled in (`RateLimiting`). Mark a setting the app cannot run without `[Required]` (a number, `[Range]`) and stop there: no format checks and no tests of invalid settings, because running the app shows those mistakes.

### Code rules

**Every functionality lives in exactly one module: never in two, and never in the host. All admin logic lives in Operations** (ADR-0008).

Changing code under `api/src/`: the rules are the tests in `api/tests/Architecture.Tests`, and the README's "Inside a module" tree shows where each kind of code goes. Each test class's header states its rules and the ADR behind them; `ModuleLayoutTests` lists the steps to add a module. Run them with `dotnet test api/tests/Architecture.Tests` (no Docker needed). A rule change updates its test in the same commit. Each fact has one home: a module's folders in the README's tree, rules in the tests, reasons in the ADRs.

### Checks

`scripts/dotnet-ci.sh` runs the .NET checks exactly as CI does: locked restore, format, build, tests, EF model. `scripts/web-ci.sh` does the same for the Angular app: lint, format, build, unit tests. `scripts/e2e.sh` runs the browser end-to-end tests (`ui/tests/EndToEnd.Tests`): it starts the whole stack from the Aspire AppHost and drives the Angular app with Playwright's Chromium; `dotnet-ci.sh` skips them. Run `scripts/e2e.sh` when a change touches `ui/`, `aspire/` or how the API starts.

When a CI check fails, tell the user which one and why, then fix it, in its own commit when the cause is older than your change.

On Windows, run them through Git Bash: `& "$env:ProgramFiles\Git\bin\bash.exe" -c 'scripts/dotnet-ci.sh'`.
