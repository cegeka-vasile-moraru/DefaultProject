# OAuth/OIDC Provider & Token-Handling Research for .NET + Angular Booking System

Scope note: this covers the **auth mechanism only** — which OAuth/OIDC provider or pattern to use, and how tokens should flow between the Angular SPA and the .NET API. Whether "Identity" is a separate DDD aggregate/bounded context from Booking is a **separate, already-tracked question** and is deliberately out of scope here.

---

## 1. Self-hosted options

### 1.1 Duende IdentityServer

Duende IdentityServer is the actively-maintained successor to the archived open-source IdentityServer4, built on ASP.NET Core, implementing OAuth 2.x / OpenID Connect as a full-featured, extensible identity provider (authorization code flow, client credentials, device flow, PKCE, dynamic client/scope config, etc.).

**Licensing (verified current terms, checked against the vendor's own pricing page):**
- Duende IdentityServer has required a **paid commercial license for production use** since the v5/.NET 5 era (this is the well-known move away from the free IdentityServer4 era). Source: [Duende Docs — Licensing](https://docs.duendesoftware.com/general/licensing/), [Duende Software License Agreement](https://duendesoftware.com/license/SoftwareLicense.pdf).
- Current paid tiers (annual, billed yearly), per [duendesoftware.com/pricing](https://duendesoftware.com/pricing):
  - **Lite** — $5,750/yr: 1 production deployment, 2 client IDs, 2 BFF front-ends
  - **Standard** — $12,500/yr: 1 production deployment, 10 client IDs, 10 BFF front-ends
  - **Advanced** — $24,900/yr (marked "most popular"): 2 production deployments, 30 client IDs, 30 BFF front-ends
  - **Custom** — negotiated, unlimited scale
  - `Duende.BFF` does **not** require a separate license — BFF front-ends are bundled into the same per-tier count as above.
- **Free option**: **Community Edition** — verified directly on [duendesoftware.com/products/communityedition](https://duendesoftware.com/products/communityedition): "feature-equivalent to Standard" with "no artificial caps, no disabled modules" (no stated client-count limit), free, but restricted by *organizational* eligibility, not project size: for-profit orgs need **"less than $1M USD projected annual gross revenue and access to less than $3M USD in capital facilities"**; non-profits/charities need a **"published annual budget under $1M USD."** It also explicitly cannot be used to build software you sell to other companies (redistribution isn't covered) — it's for self-hosted use by a qualifying org running its own product. You apply and must keep re-qualifying as the org grows.
- Microsoft's own docs flag this explicitly for anyone still using the old ASP.NET Core SPA templates: *"Duende Software might require you to pay a license fee for production use of Duende Identity Server."* Source: [Microsoft Learn — Use Identity to secure a Web API backend for SPAs](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity-api-authorization?view=aspnetcore-10.0).

**Verdict on licensing**: for a small greenfield hobby/learning project run by an individual (not a company with revenue), Community Edition would likely qualify and is free — but it is a *discretionary, revenue-gated* free tier, not an unconditional open-source license, and requires an application/approval process. This is a materially different posture from a normal OSS dependency.

### 1.2 OpenIddict

OpenIddict is a free, open-source (Apache 2.0) OAuth 2.0 / OpenID Connect **server and validation** stack for .NET, built directly on ASP.NET Core's authentication primitives rather than as a fork of a prior commercial product.

- Fully open source under Apache License 2.0 — no revenue thresholds, no per-client-ID counting, no annual license fee, usable in commercial products without restriction. Source: [openiddict-core LICENSE.md](https://github.com/openiddict/openiddict-core/blob/dev/LICENSE.md), [OpenIddict GitHub](https://github.com/openiddict/openiddict-core).
- Supports the authorization code flow (with PKCE), client credentials, device authorization, refresh tokens, and token exchange; issues standards-compliant JWTs; integrates with EF Core, EF6, or MongoDB for storage, or a custom store. Source: [OpenIddict documentation — Introduction](https://documentation.openiddict.com/introduction), [Integrations](https://documentation.openiddict.com/integrations/).
- Works with ASP.NET Core 2.1+ (server/validation) and can also run a client stack in desktop/mobile apps. Source: [OpenIddict GitHub](https://github.com/openiddict/openiddict-core).
- Trade-off vs. Duende: OpenIddict gives you the OAuth/OIDC protocol machinery, but you own more of the "server" — an admin UI, consent screens, MFA workflows, and account-management UX are not bundled out of the box the way Duende (or a managed IdP) provides them. Expect more assembly work, but zero licensing risk and zero recurring cost.

### 1.3 ASP.NET Core Identity + JWT bearer tokens (`MapIdentityApi`, no external IdP)

Since .NET 8, ASP.NET Core Identity ships `AddIdentityApiEndpoints<TUser>()` + `MapIdentityApi<TUser>()`, which stands up ready-made `/register`, `/login`, `/refresh`, `/confirmEmail`, `/resendConfirmationEmail`, `/forgotPassword`, `/resetPassword`, `/manage/2fa`, and `/manage/info` endpoints with almost no code. Source: [Microsoft Learn — Use Identity to secure a Web API backend for SPAs](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/identity-api-authorization?view=aspnetcore-10.0).

Key facts straight from that Microsoft doc (important, and easy to miss):
- Login can issue either an **auth cookie** (`useCookies=true`) or a **bearer token pair** (access token + refresh token) via `useCookies=false`.
- **"The tokens aren't standard JSON Web Tokens (JWTs). The use of custom tokens is intentional... The token option isn't intended to be a full-featured identity service provider or token server, but instead an alternative to the cookie option for clients that can't use cookies."** This is a direct quote from Microsoft's own docs — the built-in bearer-token mode is explicitly *not* OAuth/OIDC and not meant to scale into a real IdP (no third-party client support, no consent, no standard discovery document, no interop with other resource servers expecting real JWTs from an authority).
- Refresh is built in (`POST /refresh` with the refresh token; access-token/refresh-token lifetimes configurable via `BearerTokenOptions`), but there is no PKCE, no authorization code flow, no external client registration — this is same-origin, first-party-only auth, essentially a lightweight session mechanism dressed as bearer tokens.
- Microsoft explicitly recommends the **cookie** mode for browser SPAs, not the token mode, "because, by default, the browser automatically handles [cookies] without exposing them to JavaScript."
- This option is the simplest possible integration (a few lines of `Program.cs`, no separate auth server, no IdP hosting) — appropriate for learning/prototyping or apps that will only ever have first-party clients, but it is **not** a real OAuth/OIDC implementation and doesn't give you PKCE/authorization-code-flow experience, external IdP federation, or SSO to other services.

### Summary comparison — self-hosted

| Option | License cost | Standards-compliant OAuth/OIDC | Effort to stand up | Notes |
|---|---|---|---|---|
| Duende IdentityServer | Free only if org qualifies for Community Edition (revenue-gated); otherwise $5,750–$24,900+/yr | Yes, full OIDC | Medium (well-documented, batteries-included) | Industry-standard for .NET; BFF bundled |
| OpenIddict | Free (Apache 2.0), no restrictions | Yes, full OIDC | Medium-high (fewer batteries included than Duende) | No licensing risk at any org size |
| ASP.NET Core Identity + JWT (`MapIdentityApi`) | Free | **No** — proprietary token format, first-party only | Lowest | Explicitly not meant to be a real IdP per Microsoft's own docs |

---

## 2. Managed / hosted options

### 2.1 Microsoft Entra External ID (formerly Azure AD B2C)

- Azure AD B2C is being sunset for new customers: **not purchasable by new customers since May 1, 2025**, and B2C P2 was discontinued March 15, 2026 for all customers (that date has now passed as of this writing); existing B2C customers continue running on B2C. New projects should target **Microsoft Entra External ID** instead. Source: [Microsoft Learn — Azure AD B2C FAQ](https://learn.microsoft.com/en-us/azure/active-directory-b2c/faq), [Modern42 — Azure AD B2C vs Entra External ID](https://www.modern42.com/blog/entra-external-id-next-generation-customer-identity-solution-to-replace-azure-b2c).
- Pricing: billed on **monthly active users (MAU)** — first 50,000 MAU/month free, then ~$0.03/MAU beyond that. Requires an Azure subscription for billing. Source: [Microsoft Learn — External ID Pricing](https://learn.microsoft.com/en-us/entra/external-id/external-identities-pricing).
- Setup: create an "external tenant" in the Entra admin center (or via a VS Code extension), register an app as a **Single-page application** platform with a redirect URI (e.g., `http://localhost:4200/`), then wire up MSAL Angular using the tenant/client IDs. Official quickstarts and a full Angular tutorial + sample repo exist. Source: [Microsoft Learn — Quickstart: sign in users in a SPA](https://learn.microsoft.com/en-us/entra/identity-platform/quickstart-single-page-app-sign-in), [Microsoft Learn — Tutorial: prepare an Angular SPA](https://learn.microsoft.com/en-us/entra/identity-platform/tutorial-single-page-apps-angular-prepare-app), [Azure-Samples/ms-identity-ciam-javascript-tutorial](https://github.com/Azure-Samples/ms-identity-ciam-javascript-tutorial).
- Fit: natural choice if the rest of the solution already lives in Azure (Aspire deployment targets, other Azure resources), since billing/tenant management piggybacks on the existing Azure subscription. Setup has more moving parts (tenant concepts, external vs. workforce tenants, Graph API scopes) than Auth0/Okta's onboarding flow, but it's free at small scale and is a first-party Microsoft product that will pair cleanly with a .NET Aspire + Azure-hosted setup if that's the eventual deployment target.

### 2.2 Auth0

Verified directly against the vendor's own pricing page ([auth0.com/pricing](https://auth0.com/pricing)):

- **Free** — $0/month, both B2C and B2B: up to **25,000 MAU**, 1 custom domain, passwordless auth, unlimited social connections, 5 organizations, 1 enterprise connection, self-service SSO, SCIM, basic attack protection. No credit card required.
- **Essentials** — from $35/mo (B2C) or $150/mo (B2B): higher rate limits, pro MFA, RBAC, more organizations, audit-log streaming, separate prod/dev environments.
- **Professional** — from $240/mo (B2C) or $800/mo (B2B): enhanced attack protection, custom DB connections, enterprise MFA, cross-app SSO.
- **Enterprise** — custom/"contact us": 99.99% SLA, private deployment option.
- Yearly billing is 11× the monthly price (effectively one month free).
- Fit: best "fastest path to a working login screen" of the hosted options — mature Angular/SPA quickstarts, well-documented Authorization Code + PKCE flow out of the box, and the free tier comfortably covers a small/learning project indefinitely.

### 2.3 Okta

Verified directly against the vendor's own pricing page ([okta.com/pricing](https://www.okta.com/pricing/)) — and this **corrects** a widely-repeated but wrong figure from third-party pricing aggregators, which claim a "25,000 MAU free tier" for Okta that appears to be contamination from Auth0's number, not Okta's actual offer:

- Okta's actual free option is the **Integrator Free Plan**: free, but capped at **10 active users** and restricted to **non-production** environments (rate-limited to 100 authentications/minute). This is a dev sandbox, not a usable free tier for even a small live project.
- Okta's **Workforce Identity** line (SSO/MFA for employees logging into internal tools) is priced per-user/month: Starter $6, Core Essentials $14, Essentials $17 (most popular) — but this product line is for employee/workforce identity, not for authenticating external customers of an app, so it's the wrong product for this use case regardless of price.
- The relevant product for a customer-facing SPA login (a "CIAM"/Customer Identity scenario, same category as Auth0 or Entra External ID) is priced completely differently and far less accessibly: **Enterprise Base Platform starts at $3,000/month** as a required foundation, with B2C/B2B feature suites layered on top at custom pricing.
- Fit: **not viable for a small/learning project.** There is no meaningful free production tier for customer-identity use, and the entry price point for the relevant product ($3,000/mo minimum) is aimed at organizations far larger than this project. Okta only makes sense here as a "what does enterprise CIAM pricing look like" reference point, not as a candidate to actually adopt.

### Summary comparison — managed

| Option | Free tier for this use case | Setup complexity for small Angular+`.NET` project | Best fit when |
|---|---|---|---|
| Entra External ID | 50k MAU free | Medium (tenant/Graph concepts) | Already on Azure / .NET-first shop |
| Auth0 | 25k MAU free | Low (best-documented quickstarts) | Want fastest working login, vendor-neutral |
| Okta | None realistic (10-user non-prod sandbox only; CIAM starts at $3,000/mo) | N/A — priced out of range | Enterprise workforce/CIAM identity at scale, not this project |

---

## 3. Token-handling patterns for the Angular SPA ↔ .NET API

The authoritative source here is the IETF **"OAuth 2.0 for Browser-Based Applications"** best-practice document, which reached RFC status as **RFC 10017** (BCP). It supersedes ad-hoc advice and is the closest thing to a definitive standard for exactly this question. Source: [oauth.net summary](https://oauth.net/2/browser-based-apps/), [RFC 10017](https://www.rfc-editor.org/rfc/rfc10017).

It describes three architectures, in decreasing order of security:

1. **Backend-for-Frontend (BFF)** — the .NET backend acts as a confidential OAuth client, performs the Authorization Code + PKCE flow itself, and holds the access/refresh tokens **server-side**. The browser only ever receives an `HttpOnly`, `Secure`, `SameSite` session cookie identifying the server-side session; the BFF looks up the real OAuth tokens and attaches them when proxying calls to the resource server (or to the .NET API itself, if the BFF *is* the API). JavaScript never sees a token at all.
   - **XSS/theft implication**: an XSS bug in the Angular app can still ride the session cookie to make authenticated calls *while the victim is on the page*, but it **cannot exfiltrate a long-lived bearer token** to replay later from an attacker-controlled machine, because no token is ever placed in JS-reachable storage. This is the core security win.
   - Concrete implementation on .NET: **`Duende.BFF`** — a NuGet package providing session management, an authenticated reverse-proxy (YARP-based) for API calls, and built-in CSRF protection. Per Duende's own docs, the package itself is **"free for development, testing and personal projects, but production use requires a license"** — consistent with the earlier pricing-page finding that BFF front-ends are counted as part of each IdentityServer tier (2/10/30 depending on plan). The docs describe BFF as authenticating "against" an identity provider via standard OIDC flows but do not explicitly confirm or deny use against a non-Duende issuer (e.g., OpenIddict, Entra External ID) independent of the license question — that would need direct confirmation from Duende before relying on it. Source: [Duende Docs — BFF](https://docs.duendesoftware.com/bff/), [Duende — Quick Guide to BFF](https://duendesoftware.com/learn/quick-guide-to-bff-backend-for-frontend), [Duende blog — Securing SPAs with the BFF Pattern](https://duendesoftware.com/blog/20210326-bff). A custom BFF (cookie auth + `HttpClient` holding tokens in a server-side session/cache, reverse-proxying via YARP) is a well-trodden, license-free alternative if avoiding that dependency — this is the option paired with OpenIddict in the recommendation below.

2. **Token-mediating backend** — a backend obtains tokens as a confidential client and hands the **access token** (but not the refresh token) to the SPA for direct calls to the resource server. Reduces refresh-token exposure but still puts an access token in the browser, so it's a middle ground the RFC treats as "moderate" security, not top-tier.

3. **Browser-based OAuth client (SPA-held tokens)** — the Angular app itself runs the Authorization Code + PKCE flow and stores tokens directly (in memory, `sessionStorage`, `localStorage`, or IndexedDB). This is the traditional "pure SPA" pattern (what MSAL/`angular-oauth2-oidc`/`oidc-client-ts` do by default).
   - RFC 10017 is explicit that this is the **least secure** of the three: "code, tokens, and storage are all visible to any JavaScript running on the page." A single XSS vulnerability can exfiltrate the token directly.
   - It explicitly recommends **against** using the Cookie API as JS-accessible token storage, and treats `localStorage` as strictly worse than in-memory storage (survives page reloads, but is trivially readable by any injected script and persists for an attacker to exfiltrate at leisure).
   - It flags refresh tokens as a **higher-value target** than access tokens for pure browser clients — "the risk of a leaked refresh token is greater than leaked access tokens, since an attacker may... continue using the stolen refresh token to obtain new access tokens potentially without being detectable" — and says authorization servers should carefully weigh whether to issue refresh tokens to browser-only clients at all (vs. short-lived access tokens + silent re-authentication via a hidden iframe, which itself has UX/third-party-cookie problems in modern browsers).

**Bottom line on the tradeoff**: BFF eliminates token-in-browser exposure entirely at the cost of an extra server-side component (session store, reverse proxy) and slightly more infrastructure; SPA-held tokens are simpler to build and reason about locally but hand an attacker who achieves any XSS a direct path to stealing a bearer credential that works from anywhere.

---

## 4. Authorization Code + PKCE vs. deprecated Implicit flow; refresh-token handling

- **PKCE (RFC 7636)** — "Proof Key for Code Exchange" — was designed to stop authorization-code-interception attacks against public clients (native/mobile apps originally, now treated as mandatory for SPAs too): the client generates a random `code_verifier`, derives a `code_challenge` (SHA-256), sends the challenge with the authorization request, and presents the original verifier when exchanging the code for tokens — binding the two legs of the flow together so a stolen authorization code is useless without the verifier. Source: [RFC 7636](https://datatracker.ietf.org/doc/html/rfc7636), [oauth.net — PKCE](https://oauth.net/2/pkce/).
- **Implicit flow is deprecated** — it returned access (and optionally ID) tokens directly in the URL fragment, with no token-endpoint round-trip, meaning it could never use PKCE and leaked tokens into browser history/referrers/logs. The OAuth 2.0 Security BCP recommends against it, and **OAuth 2.1 removes the Implicit grant from the spec entirely**. Source: [oauth.net — Implicit Flow (Deprecated)](https://oauth.net/2/grant-types/implicit/).
- **Current standard for SPAs**: Authorization Code flow + PKCE, full stop — required in practice for all public clients. Per RFC 9700 itself (fetched directly from [rfc-editor.org/rfc/rfc9700.html](https://www.rfc-editor.org/rfc/rfc9700.html)): **"For confidential clients, the use of PKCE is RECOMMENDED, as it provides strong protection against misuse and injection of authorization codes."** — so PKCE is now recommended even for confidential clients (like a BFF), not just public/browser clients. Published Jan 2025 as BCP 240.
- **Refresh-token handling per RFC 9700** (the current IETF security BCP, superseding the older RFC 6819 draft-level advice), quoted directly from the RFC text:
  - **"Refresh tokens for public clients MUST be sender-constrained or use refresh token rotation as described in Section 4.14."**
  - **Refresh token rotation**: every time a refresh token is used to get a new access token, a **new refresh token is issued and the old one is invalidated** — turns a stolen-but-unused-yet refresh token into a single-use bearer that, if replayed after the legitimate client has already rotated it, signals token theft to the authorization server (which can then revoke the whole token family).
  - **Sender-constraining** (mutual TLS or DPoP) is the alternative/complementary mechanism — binds the token to a private key held by the client so a bare stolen token is unusable elsewhere. Heavier to implement than rotation; DPoP is the more realistic option for a browser-hosted or BFF-hosted client than mTLS.
  - Source: [RFC 9700 (RFC Editor, HTML)](https://www.rfc-editor.org/rfc/rfc9700.html), [RFC 9700 PDF](https://www.ietf.org/rfc/rfc9700.pdf), [RFC 9700 — RFC Editor info](https://www.rfc-editor.org/info/rfc9700/).
  - Practically: in a **BFF topology**, the refresh token never leaves the server, so rotation/sender-constraining is handled entirely server-side and is much easier to get right (this is exactly what `Duende.BFF` or a custom BFF session manager does for you). In a **pure SPA topology**, you are relying on the authorization server enforcing rotation and on short access-token lifetimes to bound the blast radius of a leaked token, since you can't safely keep a long-lived refresh token in the browser at all per RFC 10017's guidance above.

---

## Recommendation

**Use OpenIddict as the token issuer, with a BFF sitting in front of the Angular SPA, and treat the Authorization Code + PKCE flow as an internal implementation detail the BFF owns — the SPA itself should never see a token.**

Reasoning, given this is a small greenfield **learning** project (Workshop/Specialist/Booking/Service/Customer/TimeSlot/Identity/Notifications on .NET Aspire + Docker):

1. **Provider — OpenIddict over Duende or a managed IdP.** Duende's licensing is now a genuine trap for a project like this: Community Edition is free today, but it's a revenue-gated grant you have to apply for and keep re-qualifying for, not an unconditional OSS license — an odd foundation for a project meant to demonstrate solid engineering choices. A managed IdP (Entra External ID / Auth0) is the pragmatic choice for a *real product* that doesn't want to own an auth server, but it teaches you almost nothing about the OAuth/OIDC mechanism itself — you configure a dashboard and consume MSAL/Auth0-SDK. Since the explicit goal here is to **understand real tradeoffs**, not just ship fastest, OpenIddict is the sweet spot: it's genuinely free with no strings, standards-compliant (real JWTs, real discovery document, real authorization code + PKCE), and because it's "just" ASP.NET Core middleware you end up building and understanding the pieces (client registration, scopes, token endpoint, refresh rotation) that a managed IdP or Duende would otherwise hide behind a dashboard or a paid black box. Skip plain ASP.NET Core Identity + `MapIdentityApi` bearer tokens — Microsoft's own docs are explicit that this is not a real OAuth implementation ("not intended to be a full-featured identity service provider"), so it would teach the wrong lesson for a project whose stated purpose is to learn the mechanism properly, even though it's the least amount of code.

2. **Topology — BFF over SPA-held tokens**, once the earlier (separately tracked) Identity-boundary question settles: RFC 10017 is unambiguous that pure browser-held tokens are the least secure of the three documented patterns, and a leaked refresh token in an SPA is a standing, hard-to-detect liability. A BFF is more infrastructure (a session store, a reverse-proxy layer, cookie configuration), but for a .NET Aspire + Docker solution that's already going to have multiple backend services and an API gateway-shaped thing, adding a BFF is a natural extra node in the topology rather than a foreign concept — and it's a more valuable, more transferable skill to practice than wiring `oidc-client-ts` into Angular and hoping the token never gets stolen. You do **not** need `Duende.BFF` specifically to get the BFF pattern — a hand-rolled cookie-auth + reverse-proxy BFF talking to OpenIddict as the token issuer is a fully standards-compliant, zero-license-cost combination, and building it by hand (rather than taking Duende's package) is arguably better for the stated learning goal, at the cost of more DIY plumbing (CSRF tokens, YARP or similar for API forwarding, session storage). Worth noting: `Duende.BFF` itself is free for development/testing/personal projects (production is what triggers the license), so at this project's current greenfield/learning stage cost isn't actually the reason to avoid it — the reason is that hand-rolling the BFF exposes the mechanics (session handling, token forwarding, CSRF) that a ready-made package would otherwise hide, which is more valuable given the stated goal of understanding real tradeoffs.

3. **Flow/refresh mechanics**: implement Authorization Code + PKCE end-to-end. Older guidance treated PKCE as a public-client-only concern, but RFC 9700 now explicitly recommends it for confidential clients too (which is what the BFF is) — so this isn't just cargo-culting what public clients do, it's the current documented best practice regardless of client type. Pair it with refresh token rotation configured on the OpenIddict server side; since the refresh token lives entirely inside the BFF, rotation is cheap to enable there and the highest-value target (the refresh token) never risks browser exposure in the first place.

**If the priority shifts from "learn the mechanism" to "ship something and move on"**, the answer inverts: pick Auth0 (best free tier + best docs for a small project) and let its Angular SDK handle Authorization Code + PKCE directly in the SPA (accepting the RFC 10017 token-exposure tradeoff) — that's the fastest path to a working login screen and is a perfectly defensible choice for a project that isn't specifically trying to internalize OAuth internals. But given the way this question was framed (explicitly wanting real tradeoffs understood), OpenIddict + BFF is the recommended path.
