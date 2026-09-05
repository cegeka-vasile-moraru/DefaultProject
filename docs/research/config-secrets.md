# Startup Configuration & Secrets Strategies — .NET API + Angular UI (Aspire/Docker solution)

Scope: comparing (a) Infisical, (b) a database-backed configuration store, (c) conventional/native
options (.NET User Secrets, Azure App Configuration, Azure Key Vault, AWS Secrets Manager, Angular
environment files + runtime config endpoint) for a greenfield booking-system solution
(Workshop / Specialist / Booking / Service / Customer / TimeSlot / Identity / Notifications modules)
that uses **.NET Aspire** for orchestration and **Docker** for containerization.

---

## 0. Baseline: how .NET config and Aspire config actually work

.NET's configuration system is a layered key/value model: each configuration provider is added to an
`IConfigurationBuilder`/`ConfigurationManager` in order, and later providers override earlier ones. The
default host (`Host.CreateApplicationBuilder` / `WebApplication.CreateBuilder`) wires up
`appsettings.json`, `appsettings.{Environment}.json`, User Secrets (Development only), environment
variables, and command-line args, in that precedence order.
Source: [Configuration in ASP.NET Core — Microsoft Learn](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/configuration/?view=aspnetcore-10.0)

Anything that plugs into this model — Infisical's provider, Azure App Configuration, Azure Key Vault,
AWS Secrets Manager, or a hand-rolled DB provider — is "just" another `IConfigurationProvider` that gets
merged into the same `IConfiguration` tree and can be bound with the Options pattern
(`IOptions<T>` / `IOptionsSnapshot<T>` / `IOptionsMonitor<T>`).

**.NET Aspire** doesn't replace this model — it operates one layer up, in the **AppHost** project, which
declaratively describes the application's resources (projects, containers, databases) and how they're
wired together (connection strings, service discovery URLs, parameters), then hands those values to each
service *as environment variables* at run/publish time. `builder.AddServiceDefaults()` in each service
project adds OpenTelemetry, health checks, resilience, and service discovery — but the actual secret/config
*values* still have to come from somewhere, which is where (a)/(b)/(c) plug in.
Sources: [What is the Aspire AppHost?](https://learn.microsoft.com/en-us/dotnet/aspire/fundamentals/app-host-overview) (redirects to [aspire.dev/get-started/app-host](https://aspire.dev/get-started/app-host/)); [Aspire service discovery](https://learn.microsoft.com/en-us/dotnet/aspire/service-discovery/overview)

Aspire has a first-class notion of **external parameters** for exactly this seam:
`builder.AddParameter("name", secret: true)` declares a value the AppHost needs but doesn't own. Aspire
resolves it, in order, from: (1) environment variables shaped `Parameters__{name}`, (2) the `Parameters`
section of `appsettings.json`/user secrets on the AppHost project, or (3) an interactive prompt in the
Aspire CLI/dashboard if nothing is found. In **publish/deploy** mode the value is instead prompted for and
stored in a secure location (e.g., as a deployment secret) rather than resolved locally.
Source: [Aspire external parameters and secrets](https://aspire.dev/fundamentals/external-parameters/)

Aspire also ships an **Azure Key Vault hosting integration** (`Aspire.Hosting.Azure.KeyVault`): the AppHost
can provision/reference a Key Vault and hand a reference to it to a project via `WithReference(keyVault)`,
and the companion **client integration** (`Aspire.Azure.Security.KeyVault`) registers a `SecretClient` via
DI and optionally surfaces vault secrets through `IConfiguration`. There is **no equivalent first-party
Aspire integration for Infisical, AWS Secrets Manager, or a generic database-backed provider** as of this
writing — those would be wired in manually inside the service project's `Program.cs`, same as in any other
.NET app; Aspire's AppHost only special-cases Azure Key Vault among the secret managers covered here.
Sources: [Aspire.Hosting.Azure.KeyVault on NuGet](https://www.nuget.org/packages/Aspire.Hosting.Azure.KeyVault), [Set up Azure Key Vault in the AppHost](https://aspire.dev/integrations/cloud/azure/azure-key-vault/azure-key-vault-host/), [Azure Key Vault client integration](https://aspire.dev/integrations/cloud/azure/azure-key-vault/azure-key-vault-client/)

For Docker specifically: Aspire is decoupled from any particular deployment target. `aspire publish` can
generate a `docker-compose.yml` + `.env` file (via the `Aspire.Hosting.Docker` package, a preview feature
as of Aspire 9.2), turning the AppHost's resource graph into plain Compose services/env vars — i.e.
whatever config/secrets strategy you pick still has to work when the "orchestrator" is just Docker Compose
reading a `.env` file, not the Aspire AppHost itself.
Sources: [Aspire Docker integration](https://learn.microsoft.com/en-us/dotnet/aspire/deployment/docker-integration), [Aspire deployment overview](https://learn.microsoft.com/dotnet/aspire/deployment/overview)

---

## (a) Infisical

**What it is**: an open-source secrets management platform (Infisical Cloud or self-hosted) with SDKs,
a CLI, Kubernetes operator, and framework integrations.
Source: [Infisical GitHub](https://github.com/infisical/infisical)

**.NET API — startup pull**: The official `Infisical.Sdk` NuGet package authenticates as a machine
identity (Universal Auth: client ID + client secret, or LDAP auth) via `LoginAsync()`, then pulls secrets
with `ListAsync()` for a given project/environment/path. It supports a
`SetSecretsAsEnvironmentVariables = true` option that dumps fetched secrets into process environment
variables at startup. There is also an official `IConfigurationProvider`
(`infisical-dotnet-configuration` on GitHub) that plugs Infisical straight into `IConfiguration`, using the
same machine-identity auth.
Sources: [Infisical .NET SDK docs](https://infisical.com/docs/sdks/languages/dotnet), [infisical-dotnet-sdk (GitHub)](https://github.com/Infisical/infisical-dotnet-sdk), [infisical-dotnet-configuration (GitHub)](https://github.com/Infisical/infisical-dotnet-configuration)

**Runtime / hot-reload**: The SDK/provider documentation describes a load-once-at-startup pattern (secrets
fetched during `LoginAsync`/`ListAsync` and materialized into config/env vars). No polling or push-based
hot-reload mechanism is documented for the .NET SDK — if you need runtime updates you'd have to build your
own refresh loop around the SDK client, similar to what Azure App Configuration does for you out of the box.

**Angular UI**: Infisical has no browser/SPA-side story — it's a backend secret store. For Angular, the only
sane use is server-side: either the .NET API fetches Infisical secrets and exposes a **runtime config
endpoint** the SPA calls at startup (see the "Angular" sub-section under (c) below), or a build/deploy
pipeline step injects Infisical secrets as env vars consumed by a Docker entrypoint script that stamps them
into a served `config.json`/`env.js`. Infisical does not remove the fundamental Angular constraint that
nothing baked into the JS bundle can be a real secret.

**Local-dev ergonomics**: A new developer needs either (1) an Infisical Cloud account + project access
(free tier: 5 identities, 3 projects, 3 environments), or (2) a self-hosted instance, which Infisical makes
fairly easy via a single Docker image or a `docker-compose` bundle that also stands up Postgres + Redis for
you. Either way, this is a genuinely new piece of infrastructure/tooling a new hire must be onboarded onto
(an account, a machine identity, or a local container stack) before `dotnet run` works end-to-end — more
setup than User Secrets, comparable to standing up a local Azure Key Vault/Azurite equivalent.
Sources: [Infisical self-hosting overview](https://infisical.com/docs/self-hosting/overview), [Infisical pricing (community summary, cross-checked against infisical.com/docs)](https://envmanager.com/blog/infisical-pricing)

**Docker / Aspire compatibility**: Runs cleanly in Docker (official Docker/Compose/Helm/K8s deployment
options are documented). No first-party Aspire AppHost integration exists (unlike Azure Key Vault) — you'd
wire the SDK into each service's `Program.cs` yourself and, if you want the AppHost to *provision* a local
Infisical container as an Aspire resource, you'd do it as a generic `AddContainer` resource, not a
purpose-built Aspire integration package.

**Cost / self-hosting burden / maturity**: Open-source core is free to self-host indefinitely (no
per-identity fee); Infisical Cloud is free up to 5 identities/3 projects/3 environments, then ~$18/identity/
month on the Pro plan, where "identity" counts both humans and machine identities (services, CI jobs,
etc.) — this can add up quickly for a multi-service Aspire solution (8 modules × environments × CI could
burn through the free tier fast). Enterprise features (SSO, gateways) are paywalled even self-hosted.
Community adoption is real but smaller than the hyperscaler secret managers; it's a relatively young
project (first released ~2022) compared to AWS Secrets Manager/Azure Key Vault.
Sources: [Infisical self-hosting overview](https://infisical.com/docs/self-hosting/overview), [Infisical pricing teardown (secondary, useful for concrete numbers)](https://envmanager.com/blog/infisical-pricing)

---

## (b) Database-backed configuration store (custom provider)

**What it is**: a hand-rolled `IConfigurationSource`/`ConfigurationProvider` that reads key/value rows out
of your own database (e.g., a `Settings` table) into `IConfiguration` at startup. Microsoft's own docs
demonstrate this pattern explicitly, using EF Core.

**.NET API — startup pull**: Implement `IConfigurationSource.Build()` to return a `ConfigurationProvider`
subclass whose `Load()` override queries the DB (via an `EntityConfigurationContext : DbContext`) and
populates the provider's internal `Data` dictionary (case-insensitive). Register it once via
`builder.Configuration.AddEntityConfiguration()` before `builder.Build()`. Values then bind through the
normal Options pattern (`IOptions<WidgetOptions>` etc.).
Source: [Implement a custom configuration provider — Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/core/extensions/custom-configuration-provider)

**Runtime / hot-reload**: Microsoft's own docs are explicit about the limitation: *"The provider reads a
database table into configuration at startup. The provider doesn't query the database on a per-key basis.
Reload-on-change isn't implemented, so updating the database after the app has started will not affect the
app's configuration."* You'd have to build polling/change-notification yourself (e.g., a background
`IHostedService` that re-`Load()`s on a timer and calls `IConfigurationRoot.Reload()`, or a SignalR/DB-
trigger push) to get anything resembling Azure App Configuration's dynamic refresh. This is real, uncompensated engineering work.
Source: [Implement a custom configuration provider — Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/core/extensions/custom-configuration-provider)

**Angular UI**: No different from any other backend-owned config — the SPA would call a runtime config
endpoint on the API (which itself reads the DB-backed values). This is actually one of the more natural
fits for the "database-backed" idea generally, since a booking system's *non-secret* runtime config
(feature flags per Workshop, business hours defaults, TimeSlot granularity, etc.) is plausibly data anyway
— but *secrets* (connection strings, JWT signing keys, third-party API keys for Notifications) are a bad
fit for a plain DB table unless you add your own encryption-at-rest layer, which none of the official
Microsoft sample does.

**Local-dev ergonomics**: Very good *if* you already have the DB running locally (which, with EF Core
migrations and Aspire's SQL/Postgres container resources, a new dev typically does anyway) — no new
account, no new tool, just `dotnet run` against a local DB seeded with default settings. This is the
cheapest option to onboard a new developer onto.

**Docker / Aspire compatibility**: Trivial — Aspire already provisions the database container as a
resource and passes its connection string to the API project via `WithReference`; the custom provider just
consumes `builder.Configuration.GetConnectionString(...)` the same way any EF Core `DbContext` would. No
friction, but also no synergy beyond "it's just a DbContext."

**Cost / self-hosting burden / maturity**: Zero new infrastructure or license cost (reuses the app's own
database). Zero community tooling/maturity, though, because this is a pattern, not a product: you own 100%
of the code for encryption, auditing, access control, secret rotation, and reload-on-change. Microsoft
documents the *mechanism* but explicitly frames it as a DIY exercise, not a hardened secrets solution —
there is no equivalent of Key Vault's HSM backing, audit logging, or RBAC without building it yourself.

---

## (c) Conventional / native options

### .NET User Secrets

**Startup pull**: The Secret Manager tool (`Microsoft.Extensions.Configuration.UserSecrets`) stores
secrets as JSON on the *local machine's user profile directory*, outside the project tree, keyed by a
`UserSecretsId` GUID in the `.csproj`. It's registered via the File Configuration Provider and — as of
.NET 7+ — is one of the default providers wired in automatically for `Development` environment, loaded
after `appsettings.json`/`appsettings.{Environment}.json` so it overrides them.
Source: [Safe storage of app secrets in development — Microsoft Learn](https://learn.microsoft.com/en-us/aspnet/core/security/app-secrets?view=aspnetcore-10.0)

**Hot-reload**: None needed/intended — it's explicitly a *development-only* mechanism, never used in
staging/production, and values are static until you re-run `dotnet user-secrets set` and restart.

**Angular**: N/A directly — User Secrets is a .NET/backend-only mechanism. It's still relevant to Angular
indirectly if the SPA fetches its runtime config from the API, since the API's own dev secrets (e.g., a
dev OAuth client secret used to sign a dev token) would live here.

**Local-dev ergonomics**: Best-in-class for a solo/small team — `dotnet user-secrets set "Key" "Value"` and
you're done, no server, no account, no network dependency, nothing to run in Docker. This is Microsoft's
own recommended answer to "how do I keep secrets out of source control in dev."

**Docker / Aspire compatibility**: Aspire explicitly supports reading **AppHost** parameters from user
secrets on the AppHost project (`Parameters` section) as one of its resolution sources, so this composes
directly with Aspire's external-parameters model for local `aspire run` sessions. It does *not* travel into
a container image (secrets stay on the host filesystem), so it is dev-only — appropriately, since these
are dev secrets in the first place.
Source: [Aspire external parameters and secrets](https://aspire.dev/fundamentals/external-parameters/)

**Cost / maturity**: Free, built into the SDK, extremely mature (part of ASP.NET Core since 2016-era
.NET Core), and it is the option every ASP.NET Core tutorial and the official docs point to for local dev.
Not viable for staging/production or for anything that must be shared across a team without also sharing
the machine.

---

### Azure App Configuration

**What it is**: a managed key/value + feature-flag store meant to *complement* Key Vault (Key Vault holds
secrets; App Configuration holds everything else, plus can hold *references* to Key Vault secrets so you
get one unified `IConfiguration` view).
Source: [What is Azure App Configuration? — Microsoft Learn](https://learn.microsoft.com/en-us/azure/azure-app-configuration/overview)

**.NET API — startup pull + hot-reload**: The `Microsoft.Extensions.Configuration.AzureAppConfiguration`
provider plugs into `IConfigurationBuilder` and, distinctively among all options compared here, has
**built-in dynamic refresh**: it caches values and re-checks the store on a configurable interval,
triggered by incoming requests (refresh happens asynchronously, doesn't block the triggering request).
Microsoft's docs are explicit that you must bind via `IOptionsSnapshot<T>` (not `IOptions<T>`, which is
captured once at startup and never re-read) if you want a strongly-typed options object that actually
reflects refreshed values.
Source: [Tutorial: Use dynamic configuration in an ASP.NET Core app — Microsoft Learn](https://learn.microsoft.com/en-us/azure/azure-app-configuration/enable-dynamic-configuration-aspnet-core)

**Angular**: No client-side SDK story relevant to a browser SPA; same pattern as everything else here —
API reads App Configuration, then either serves values to Angular via a runtime config endpoint, or bakes
non-secret values into environment files at CI build time.

**Local-dev ergonomics**: Requires an Azure subscription and a provisioned App Configuration resource (a
Free tier exists: 3 stores/region, 10 MB, 1,000 requests/day, no SLA — usable for a small team's shared dev
store) — every developer needs network access + an identity (Azure AD / connection string) to reach it, so
it's a step up in friction from User Secrets or a local DB, comparable to Infisical Cloud.
Source: [Azure App Configuration pricing](https://azure.microsoft.com/en-us/pricing/details/app-configuration/)

**Docker / Aspire compatibility**: No dedicated Aspire hosting integration comparable to the Key Vault one
was found in official docs/NuGet search — you'd add the `Microsoft.Extensions.Configuration.
AzureAppConfiguration` provider manually in each service's `Program.cs`, passing a connection string that
itself could come through an Aspire parameter. Works fine in Docker (it's just an outbound HTTPS call to
Azure), no special container concerns.

**Cost / maturity**: Very mature, first-party Microsoft product, tight ASP.NET Core integration
(quickstarts for .NET, ASP.NET Core, .NET Framework, Java Spring, Node, Python, Go). Free tier exists;
Standard tier adds SLA (99.95%) and higher throughput. Ties you to Azure specifically (relevant if the
solution might target AWS/on-prem later).
Sources: [Azure App Configuration overview](https://learn.microsoft.com/en-us/azure/azure-app-configuration/overview), [pricing](https://azure.microsoft.com/en-us/pricing/details/app-configuration/)

---

### Azure Key Vault

**.NET API — startup pull**: The Key Vault **configuration provider**
(`Azure.Extensions.AspNetCore.Configuration.Secrets`) loads vault secrets straight into `IConfiguration`
at startup, typically authenticating via `DefaultAzureCredential` (which transparently supports Azure CLI
login locally and Managed Identity in Azure) or a scoped-down `ManagedIdentityCredential` in production.
Source: [Azure Key Vault configuration provider in ASP.NET Core — Microsoft Learn](https://learn.microsoft.com/en-us/aspnet/core/security/key-vault-configuration?view=aspnetcore-10.0)

**Hot-reload**: The configuration-provider path supports a reload interval (poll-based), similar in spirit
to App Configuration but simpler — it's specifically a secrets store, not a general dynamic-config/feature-flag
system. For on-demand access without full reload semantics, apps can instead inject a `SecretClient`
directly and fetch on demand.

**Angular**: Same story as the rest — backend-only, exposed to Angular only via a runtime config endpoint
or CI-time bake.

**Local-dev ergonomics**: Needs an Azure subscription + Key Vault instance + an identity with access
(developer's own Azure AD login via `DefaultAzureCredential` is the documented local-dev path) — no local
emulator equivalent to Azurite for Key Vault, so local dev genuinely depends on cloud connectivity and
Azure IAM setup for every new developer.

**Docker / Aspire compatibility**: This is the **one secret manager with first-party Aspire support**:
`Aspire.Hosting.Azure.KeyVault` lets the AppHost provision/reference a vault and hand a reference to
service projects via `WithReference(keyVault)`; the companion client integration
(`Aspire.Azure.Security.KeyVault`) registers a `SecretClient` in DI, adds health checks/telemetry
automatically, and can surface secrets through `IConfiguration`/`IOptions<T>`. Role assignment is
configurable (defaults to Key Vault Administrator on the consuming project; can be scoped down to
`KeyVaultSecretsUser` via `WithRoleAssignments`). This is a real synergy point that none of the other
options in this document have with Aspire specifically.
Sources: [Set up Azure Key Vault in the AppHost](https://aspire.dev/integrations/cloud/azure/azure-key-vault/azure-key-vault-host/), [Azure Key Vault client integration](https://aspire.dev/integrations/cloud/azure/azure-key-vault/azure-key-vault-client/), [Aspire.Hosting.Azure.KeyVault (NuGet)](https://www.nuget.org/packages/Aspire.Hosting.Azure.KeyVault)

**Cost / maturity**: Extremely mature, HSM-backed, FIPS 140-2 Level 2 option available. Pricing is
per-10,000-operations on Standard tier (exact rate not surfaced on the public pricing page without the
calculator, but widely known to be sub-cent per operation — negligible for a small app's traffic); no
published free tier for the vault itself, though a new Azure account's general $200 trial credit covers
initial experimentation.
Sources: [Azure Key Vault configuration provider — Microsoft Learn](https://learn.microsoft.com/en-us/aspnet/core/security/key-vault-configuration?view=aspnetcore-10.0), [Azure Key Vault pricing](https://azure.microsoft.com/en-us/pricing/details/key-vault/)

---

### AWS Secrets Manager

**.NET API — startup pull**: AWS's own developer guide covers `AWSSDK.Extensions.NETCore.Setup`, which
wires AWS options into `IConfiguration`/DI, plus the `AWSSDK.SecretsManager` client SDK for fetching
secrets. Unlike Azure Key Vault/App Configuration, **AWS does not ship an official
`IConfigurationProvider` for Secrets Manager** — the community-maintained
`Kralizek.Extensions.Configuration.AWSSecretsManager` (MIT-licensed, actively published on NuGet) fills
that gap by wrapping the SDK client in an `IConfigurationSource`/`ConfigurationProvider`, with polling-based
reload support.
Sources: [Using AWSSDK.Extensions.NETCore.Setup and IConfiguration — AWS docs](https://docs.aws.amazon.com/sdk-for-net/v3/developer-guide/net-dg-config-netcore.html), [Kralizek.Extensions.Configuration.AWSSecretsManager (NuGet)](https://www.nuget.org/packages/Kralizek.Extensions.Configuration.AWSSecretsManager)

**Hot-reload**: Native SDK usage is fetch-on-demand (call `GetSecretValueAsync` whenever you need a
secret, optionally cache it yourself); the community configuration-provider adds periodic polling/reload if
you want `IConfiguration`-style transparency.

**Angular**: Same pattern as all backend secret stores — no browser-side relevance beyond a runtime
config endpoint.

**Local-dev ergonomics**: Requires an AWS account, IAM credentials/role, and (for the community config
provider) network access to Secrets Manager — comparable friction to Azure Key Vault/App Configuration.
LocalStack can emulate Secrets Manager locally for offline dev, but that's a third-party emulator, not
something AWS documents as a first-party local-dev story.

**Docker / Aspire compatibility**: No official or community Aspire hosting integration was found (Aspire's
first-party cloud integrations are Azure-centric; AWS support in the Aspire ecosystem is comparatively
immature). You'd configure the AWS SDK/community provider manually per service, with credentials supplied
via environment variables/IAM — which composes fine with Aspire's parameter model (an Aspire parameter
could hold the AWS access key or, better, nothing at all if using an IAM role/OIDC federation in
production), but there's no dedicated package doing this wiring for you the way there is for Key Vault.

**Cost / maturity**: Officially $0.40/secret/month + $0.05/10,000 API calls, no permanent free tier (new
accounts get ~$200 general AWS credit). Very mature, widely adopted, but the per-secret pricing model means
costs scale with the *number* of distinct secrets, not just usage — worth noting for a solution with 8
modules potentially each wanting a handful of secrets (DB connection strings, JWT keys, Notification
provider API keys, etc.), where costs are still low in absolute terms (a few dollars/month) but is a
recurring bill a purely self-hosted alternative doesn't have.
Sources: [AWS Secrets Manager pricing](https://aws.amazon.com/secrets-manager/pricing/), [Using AWSSDK.Extensions.NETCore.Setup — AWS docs](https://docs.aws.amazon.com/sdk-for-net/v3/developer-guide/net-dg-config-netcore.html)

---

### Angular environment files + runtime config endpoint

**Build-time environment files**: Angular's CLI builder (`@angular/build:application`) uses a
`fileReplacements` entry in `angular.json` to swap `src/environments/environment.ts` for a
target-specific file (e.g., `environment.development.ts`) at build time, selected via
`ng build --configuration=production` (or whatever configuration name you define). The official Angular
docs are blunt about the security implication: *"Files in `src/environments/` are bundled into your
client-side application and visible to anyone who loads the page. Never store secrets such as API keys
here. Use a server-side proxy or a secrets manager instead."*
Source: [Build environments — Angular docs](https://angular.dev/tools/cli/environments)

This is the fundamental reason "Angular environment variables" aren't a real analogue to server-side env
vars: **everything in `environment.ts` gets compiled into static JS served to the browser** — there is no
process boundary to protect a secret behind. It's appropriate only for genuinely public values (API base
URL, feature flags safe to expose, build metadata) — never for anything that grants access on its own.

**Runtime-fetched config (the actual pattern for anything environment-specific post-build)**: Angular's
own docs don't prescribe a runtime-config recipe, but the framework provides the exact hook the community
pattern relies on: `provideAppInitializer()` (the current, non-deprecated replacement for the
`APP_INITIALIZER` DI token) registers a function that Angular **awaits before bootstrap completes** — if it
returns a Promise/Observable, initialization blocks until it resolves. The standard pattern is: a
`ConfigService` whose initializer function does an HTTP `fetch`/`HttpClient.get()` of a `config.json` (or an
API's `/api/config` runtime-config endpoint) and stashes the result in memory before any component runs.
Because this happens after the JS bundle is already served but before the app renders, it decouples "what
was baked in at CI build time" from "what environment this container instance is actually running in" —
letting one Docker image be promoted through dev/staging/prod unchanged, with only the config endpoint's
response differing. This is the standard mechanism a .NET API would use to serve non-secret runtime values
(e.g., which OAuth issuer to use, feature flags, the TimeSlot module's booking-window default) to the SPA
without rebuilding it, and it composes with *any* of (a)/(b)/(c) on the backend, since it's just another API
endpoint whose implementation happens to read from Infisical/a DB/Key Vault/etc.
Sources: [`provideAppInitializer` — Angular docs](https://angular.dev/api/core/provideAppInitializer), [`APP_INITIALIZER` (deprecated) — Angular docs](https://angular.dev/api/core/APP_INITIALIZER), [Build environments — Angular docs](https://angular.dev/tools/cli/environments)

**Local-dev ergonomics**: Best possible — `environment.ts` is just a TS file, no external dependency; a
runtime-config endpoint is just another controller in the API the developer is already running.

**Docker / Aspire compatibility**: Clean fit. In an Aspire solution, the Angular app is typically its own
container resource (e.g., `AddNpmApp`/a Dockerfile-based resource) that Aspire wires up with a reference to
the API's service-discovery URL; the SPA's runtime-config fetch simply targets that discovered API URL, so
Aspire's service discovery and the runtime-config-endpoint pattern reinforce each other — Aspire solves "how
does the SPA find the API," the config endpoint solves "what should the SPA do once it's found it."

**Cost / maturity**: Free, no infrastructure, and this is the officially documented/idiomatic Angular
approach (`fileReplacements` + `provideAppInitializer`/`APP_INITIALIZER` are both stable, first-party
Angular CLI/core features, not a third-party add-on).

---

## Summary comparison

| | Startup pull | Hot-reload | Angular story | Local-dev friction | Aspire synergy | Cost/maturity |
|---|---|---|---|---|---|---|
| **Infisical** | SDK login + list secrets, or official `IConfigurationProvider` | Not documented for .NET SDK (build your own) | None direct; feeds a runtime-config endpoint | New account or self-hosted container stack | None first-party; manual wiring | Free self-hosted core; Cloud free tier small, then $18/identity/mo; younger project |
| **DB-backed config** | Custom `IConfigurationSource`/`ConfigurationProvider`, MS-documented pattern | None built-in — MS docs say reload-on-change isn't implemented | Feeds a runtime-config endpoint | Lowest — reuses the app's existing DB | Trivial — just another `DbContext` on an Aspire-provisioned DB | Free; zero product maturity, you own everything (encryption, rotation, audit) |
| **.NET User Secrets** | File-based, dev-only, auto-wired | N/A (dev-only, static) | N/A directly | Best-in-class, zero setup | Explicit source for AppHost parameters | Free, most mature, dev-only |
| **Azure App Configuration** | Provider + `IOptionsSnapshot<T>` | Yes — built-in polling refresh, documented pattern | Feeds a runtime-config endpoint | Needs Azure resource + identity (Free tier exists) | No dedicated Aspire package found | Mature, Azure-first-party, Free tier + paid tiers |
| **Azure Key Vault** | Config provider via `DefaultAzureCredential` | Poll-based reload, or on-demand `SecretClient` | Feeds a runtime-config endpoint | Needs Azure resource + identity, no local emulator | **First-party Aspire hosting + client integration** | Mature, HSM option, per-10K-ops pricing |
| **AWS Secrets Manager** | AWS SDK + community `IConfigurationProvider` (no official one) | Community provider polls; SDK is fetch-on-demand | Feeds a runtime-config endpoint | Needs AWS account/IAM (LocalStack for offline) | None found | Mature, $0.40/secret/mo + API costs, no Aspire package |
| **Angular env files + runtime endpoint** | N/A (client) | N/A for env files; runtime endpoint can reflect any backend change on next fetch | **This is the pattern** — build-time for public values, runtime fetch for anything environment-specific | Best-in-class, zero setup | Pairs naturally with Aspire service discovery | Free, first-party Angular CLI feature |

---

## Recommendation

**For this project: .NET User Secrets for local dev + a DB-backed (or plain `appsettings.{Environment}.json`
+ environment-variable) config for real secrets in Docker/deployed environments, Azure Key Vault
introduced later specifically *because* it's the one option with first-party Aspire AppHost integration,
and an Angular runtime-config endpoint (`provideAppInitializer` fetching `/api/config` from the API) for
the SPA — skip Infisical and AWS Secrets Manager for now.**

Reasoning:

1. **This is a learning-weighted greenfield project already committed to Aspire.** Aspire's own
   documented, idiomatic secret-handling story is: User Secrets for local dev (an explicit resolution
   source for AppHost `AddParameter(secret: true)` values), and Azure Key Vault as the one cloud secret
   manager it has purpose-built hosting/client integration packages for. Riding the grain of the tool you
   already chose to learn (Aspire) teaches you more relevant lessons than bolting on a secrets product
   Aspire doesn't know about.

2. **Infisical adds a second piece of always-on infrastructure (or a cloud account + per-identity billing)
   before "clone and run" works**, and its .NET story stops at "load secrets into `IConfiguration`/env vars
   at startup" — no documented hot-reload, no Aspire integration. For an 8-module solution that's still
   finding its shape, that's meaningful setup and cost overhead for capability you can get for free from
   Key Vault (which *does* have Aspire wiring) once you actually need cloud-hosted secrets. It's worth
   spinning up Infisical later as an explicit, isolated "compare secret managers" spike if the team wants
   the exploration — but it shouldn't be the default path for every developer's inner-loop.

3. **The database-backed provider is the most pedagogically interesting one to build once**, precisely
   because Microsoft's own docs are candid that it's a bare-bones sample (no reload-on-change, no
   encryption, no audit trail) — implementing it yourself for the solution's genuinely non-secret,
   frequently-tweaked business config (booking window lengths, per-Workshop feature flags, TimeSlot
   granularity defaults) is a good exercise in the Options pattern and `IConfigurationProvider`
   internals, and it reuses infrastructure (the DB) you already have via Aspire — no new moving part. Keep
   actual secrets (connection strings, JWT signing keys, Notification-provider API keys) out of that table
   though; a DB row with no HSM backing and no access-control model of its own is a poor substitute for a
   real secret manager for the things that actually gate access to something.

4. **Azure Key Vault over AWS Secrets Manager**, if/when a cloud secret manager becomes justified, simply
   because of the Aspire synergy documented above (`Aspire.Hosting.Azure.KeyVault` +
   `Aspire.Azure.Security.KeyVault`) — AWS Secrets Manager has no equivalent official Aspire package, so
   you'd be doing 100% manual SDK wiring with no orchestration help, for a service that also charges
   per-secret rather than a flat/free tier.

5. **For Angular, there is no real choice to make between "build-time" and "runtime"** — the official
   Angular docs themselves say never to put secrets in `environment.ts`, and the framework's own
   `provideAppInitializer` hook is the documented, first-party mechanism for fetching anything
   environment-specific at runtime. Use build-time environment files only for values safe to expose (API
   base path fallback, build version) and have the SPA call the .NET API's runtime-config endpoint for
   everything else. This also means the Docker image for the Angular UI can be built once and promoted
   across environments unchanged — which is exactly the property you want when Aspire (or, later,
   `docker-compose`/Kubernetes) is deciding which environment a container lands in.

Net effect: start with the free, zero-infrastructure combination (User Secrets + DB-backed non-secret
config + Angular runtime-config endpoint), and treat "add Azure Key Vault via its Aspire integration" as
the natural next step once there's a real deployed environment to protect — with Infisical kept in reserve
as an explicit, time-boxed exploration if the team wants first-hand experience with a dedicated
open-source secrets platform, rather than the default.
