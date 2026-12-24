# Auth0 sign-in for Angular -> BFF -> API

Research for issue #11, 2026-12-24. Claims link to a primary source. "Tested" means a throwaway .NET 10 app with the real SDK 1.13.0, YARP 2.3.0 and JwtBearer 10.0.16, and a stubbed Auth0. "Not confirmed" means exactly that.

## The answer

Use the **OpenID Connect Authorization Code flow with PKCE**. The **BFF is the confidential client**, registered in Auth0 as a Regular Web Application.

- **Angular** holds no token and has no Auth0 package. It navigates to the BFF to log in and calls `/api/*` with a cookie.
- **The BFF** runs the flow, keeps the tokens in the session, refreshes them, and swaps the cookie for a bearer token on each call it forwards.
- **The API** validates that token and makes every authorization decision.

This is the BFF pattern of [RFC 10017](https://www.rfc-editor.org/rfc/rfc10017.html#section-6.1) (BCP 212, August 2026), which "strongly recommends" it for business applications and those handling personal data.

**Read first: four problems with issue #11** ([details](#problems-with-the-issue-11-decision)). The default session is not in memory. Rotating refresh tokens are not safe under parallel requests with this SDK. Auth0's free plan does not include role management. RFC 9700 forbids the password grant, even though the CI test uses it.

### Why not another flow

| Option | Why not |
|---|---|
| Tokens in Angular (`auth0-angular`, `auth0-spa-js`) | Malicious script can steal the tokens or run a new flow for fresh ones, and no storage choice prevents that ([RFC 10017 §6.3.4](https://www.rfc-editor.org/rfc/rfc10017.html#section-6.3.4)). |
| Implicit | Leaks and replays access tokens ([RFC 9700 §2.1.2](https://www.rfc-editor.org/rfc/rfc9700.html#section-2.1.2)). A BFF MUST use the code grant ([RFC 10017 §6.1.3.1](https://www.rfc-editor.org/rfc/rfc10017.html#section-6.1.3.1)). |
| Client credentials | For machines: there is no user in it ([Auth0](https://auth0.com/docs/get-started/authentication-and-authorization-flow/which-oauth-2-0-flow-should-i-use)). |
| Password grant (ROPG) | "MUST NOT be used" ([RFC 9700 §2.4](https://www.rfc-editor.org/rfc/rfc9700.html#section-2.4)). Auth0 allows it only where redirects are impossible ([Auth0](https://auth0.com/docs/get-started/authentication-and-authorization-flow/resource-owner-password-flow)). |

PKCE is RECOMMENDED for confidential clients too: it stops code injection ([RFC 9700 §2.1.1](https://www.rfc-editor.org/rfc/rfc9700.html#section-2.1.1)).

## The flow

```mermaid
sequenceDiagram
    autonumber
    participant B as Browser (Angular)
    participant F as BFF
    participant A as Auth0
    participant P as API

    Note over B,A: Login (full-page navigation)
    B->>F: GET /api/auth/login?returnUrl=/bookings
    F-->>B: 302 to Auth0 /authorize (code, PKCE challenge, audience, offline_access)
    B->>A: Universal Login (password or Google)
    A-->>B: Page that posts the code to the callback
    B->>F: POST /api/auth/callback (code, state)
    F->>A: POST /oauth/token (code, PKCE verifier, client secret)
    A-->>F: ID, access and refresh token
    F-->>B: Session cookie, 302 to /bookings
    B->>F: GET /api/auth/me
    F-->>B: Name and roles, no token

    Note over B,P: API call
    B->>F: GET /api/bookings/1 (cookie, X-CSRF: 1)
    opt Access token expires within 60 s
        F->>A: POST /oauth/token (refresh token, client secret)
        A-->>F: New access token
    end
    F->>P: GET /bookings/1 (Bearer token, no cookie)
    P-->>F: 200, 401 or 403
    F-->>B: Same response

    Note over B,A: Logout (form POST)
    B->>F: POST /api/auth/logout
    F-->>B: Delete the cookie, 302 to Auth0 /v2/logout
    B->>A: GET /v2/logout?client_id&returnTo
    A-->>B: 302 to returnTo
```

## What each part does

### Angular (`ui/web`)

- **Login** is a page navigation: `location.assign('/api/auth/login?returnUrl=...')`. An XHR cannot show Auth0's page. RFC 10017 describes it as a navigation too ([§6.1.2.1](https://www.rfc-editor.org/rfc/rfc10017.html#section-6.1.2.1)).
- **Who am I**: call `GET /api/auth/me` once at startup, next to `RuntimeConfigService.load()`. It answers 200 for anonymous users too, so it never trips the 401 handling.
- **Logout** is a real form, `<form method="post" action="/api/auth/logout">`, because the browser has to follow the redirect to Auth0.
- **Route guards are UX only**: "Never rely on client-side guards as the sole source of access control" ([Angular](https://angular.dev/guide/routing/route-guards)).
- **One interceptor** adds the CSRF header and handles 401:

```ts
export const bffInterceptor: HttpInterceptorFn = (req, next) => {
  const session = inject(SessionService);
  return next(req.clone({ setHeaders: { 'X-CSRF': '1' } })).pipe(
    tap({ error: (e) => e instanceof HttpErrorResponse && e.status === 401 && session.expired() }),
  );
};
```

On 401, show "your session ended, sign in". Do not redirect automatically: Auth0's own session signs the user straight back in, so an API that rejects every token (a wrong audience, say) becomes an endless redirect loop.

### BFF (`ui/bff`)

Package: `Auth0.AspNetCore.Authentication` **1.13.0** (2026-12-21), with a `net10.0` target ([csproj](https://github.com/auth0/auth0-aspnetcore-authentication/blob/1.13.0/src/Auth0.AspNetCore.Authentication/Auth0.AspNetCore.Authentication.csproj), [NuGet](https://www.nuget.org/packages/Auth0.AspNetCore.Authentication/1.13.0)).

**What the SDK does by default**, read from its source ([registration](https://github.com/auth0/auth0-aspnetcore-authentication/blob/1.13.0/src/Auth0.AspNetCore.Authentication/AuthenticationBuilderExtensions.cs), [schemes](https://github.com/auth0/auth0-aspnetcore-authentication/blob/1.13.0/src/Auth0.AspNetCore.Authentication/ServiceCollectionExtensions.cs), [`WithAccessToken`](https://github.com/auth0/auth0-aspnetcore-authentication/blob/1.13.0/src/Auth0.AspNetCore.Authentication/Auth0WebAppAuthenticationBuilder.cs)):

| Topic | Default |
|---|---|
| Response type | `id_token`, **even when `ClientSecret` is set**. `WithAccessToken` changes it to `code` and throws at startup without a secret or client assertion. |
| PKCE | The SDK never touches it. ASP.NET Core has it on, but applies it [only when the response type is `code`](https://github.com/dotnet/aspnetcore/blob/release/10.0/src/Security/Authentication/OpenIdConnect/src/OpenIdConnectHandler.cs#L411). So `WithAccessToken` is what turns PKCE on. |
| Schemes | `Cookies` for authenticate, sign-in and challenge; `Auth0` for the OIDC handler. |
| Callback path, scopes | `/callback`; `openid profile` (no `email`). |
| Tokens | `SaveTokens = true`: all of them go into the session ticket. |

```csharp
builder.Services
    .AddAuth0WebAppAuthentication(options =>
    {
        options.Domain = auth0.Domain;             // from a validated options class
        options.ClientId = auth0.ClientId;
        options.ClientSecret = auth0.ClientSecret; // from Infisical (issue #4)
        options.CallbackPath = "/api/auth/callback";
        options.Scope = "openid profile email";
    })
    .WithAccessToken(options =>
    {
        options.Audience = auth0.Audience;
        options.UseRefreshTokens = true;           // adds offline_access
        options.RebuildPrincipalOnRefresh = true;  // otherwise role changes wait for the next login
        options.Events = new() { OnMissingRefreshToken = context => context.SignOutAsync() };
    })
    .WithSessionStore<DistributedTicketStore>();

builder.Services.Configure<CookieAuthenticationOptions>(CookieAuthenticationDefaults.AuthenticationScheme, options =>
{
    options.LoginPath = "/api/auth/login";
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
});
```

**Endpoints.** All sit under `/api/auth/` because the Angular dev server proxies only `/api`. Exact routes win over the YARP catch-all.

```csharp
auth.MapGet("/login", (string? returnUrl) => TypedResults.Challenge(
    new LoginAuthenticationPropertiesBuilder()
        .WithRedirectUri(RedirectHttpResult.IsLocalUrl(returnUrl) ? returnUrl : "/").Build(), // no open redirect
    [Auth0Constants.AuthenticationScheme]));

auth.MapPost("/logout", () => TypedResults.SignOut(
    new LogoutAuthenticationPropertiesBuilder().WithRedirectUri("/").Build(),
    [CookieAuthenticationDefaults.AuthenticationScheme, Auth0Constants.AuthenticationScheme])).RequireAuthorization();
```

**Forwarding.** YARP passes the browser's cookie on by default ([YARP](https://learn.microsoft.com/aspnet/core/fundamentals/servers/yarp/authn-authz)); RFC 10017 says the BFF removes it. Overwrite `Authorization` as well, or a browser could send its own. Tested: neither gets through.

```csharp
.AddTransforms(builder => builder.AddRequestTransform(async context =>
{
    context.ProxyRequest.Headers.Remove("Cookie");
    var token = await context.HttpContext.GetTokenAsync("access_token");
    context.ProxyRequest.Headers.Authorization = token is null ? null : new("Bearer", token);
}))
```

**401 instead of 302.** Since .NET 10, cookie authentication answers 401/403 on endpoints it recognises as APIs, using endpoint metadata ([Microsoft](https://learn.microsoft.com/aspnet/core/security/authentication/api-endpoint-auth)). YARP routes do not have that metadata. Tested: a YARP route with a policy answers 302 to `/Account/Login`; with `app.MapReverseProxy().DisableCookieRedirect()` it answers 401, or 403 for a missing role. The "XHRs get 401" rule does not help: it looks for [an `X-Requested-With` header](https://github.com/dotnet/aspnetcore/blob/release/10.0/src/Security/Authentication/Cookies/src/CookieAuthenticationEvents.cs), which this app does not send.

**CSRF.** Use both layers:

1. `SameSite=Strict` on the session cookie, which RFC 10017 says a BFF SHOULD use ([§6.1.3.2](https://www.rfc-editor.org/rfc/rfc10017.html#section-6.1.3.2)). It does not break the callback: that uses separate nonce and correlation cookies, which ASP.NET Core sets to `SameSite=None; Secure` ([source](https://github.com/dotnet/aspnetcore/blob/release/10.0/src/Security/Authentication/OpenIdConnect/src/OpenIdConnectOptions.cs)). The first page after login loads without the cookie, which is fine for a static `index.html`; Angular's own calls then send it. This browser behaviour is not tested. ASP.NET Core's default is `Lax`.
2. A required static header, `X-CSRF: 1`. `Strict` does not stop another subdomain of the same site; a custom header forces a CORS preflight, which does. Every request must carry it ([§6.1.3.3.2](https://www.rfc-editor.org/rfc/rfc10017.html#section-6.1.3.3.2)). Exempt `/api/auth/login`, `/logout` and `/callback` (navigations) and `/api/config` (public; the end-to-end tests poll it without headers).

Angular's built-in XSRF support is not needed. It covers only the client half, and skips GET and HEAD ([Angular](https://angular.dev/guide/security), [source](https://github.com/angular/angular/blob/main/packages/common/http/src/xsrf.ts)).

**Admin.** `/api/operations/admin/errors/too-many-requests` gets `.RequireAuthorization("Admin")`; the `admin-unreachable` route gets `"AuthorizationPolicy": "Admin"`. Leave the main `api` route without a policy, because the API decides.

### API (`api/src/Api`)

```csharp
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.Authority = $"https://{auth0.Domain}/";
    options.Audience = auth0.Audience;   // the API identifier in Auth0, character for character
    options.MapInboundClaims = false;    // keep "sub" as "sub"
    options.TokenValidationParameters.ValidAlgorithms = [SecurityAlgorithms.RsaSha256];
});
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
    .AddPolicy("Admin", policy => policy.RequireClaim("https://booking.example/roles", "admin"));
```

- Tested: no token 401, wrong audience 401, opaque token 401, signed in but not admin 403, admin 200.
- **An API must be registered in Auth0.** Without an `audience`, Auth0 returns an opaque token that works only for `/userinfo` ([Auth0](https://auth0.com/docs/secure/tokens/access-tokens/get-access-tokens)).
- Use **RS256**. Auth0 recommends it, and the algorithm is chosen when the API is created ([Auth0](https://auth0.com/docs/get-started/apis/api-settings)).
- The fallback policy also closes OpenAPI, Scalar and the health endpoints. Add `AllowAnonymous()` where that is unwanted.
- Auth0's quickstart uses its own `Auth0.AspNetCore.Authentication.Api` ([Auth0](https://auth0.com/docs/quickstart/backend/aspnet-core-webapi)). `AddJwtBearer` is enough here; that package adds DPoP.

### Auth0: the admin role

| | RBAC `permissions` | Namespaced roles claim from an Action |
|---|---|---|
| Lives in | Access token only ([Auth0](https://auth0.com/docs/get-started/apis/enable-role-based-access-control-for-apis)) | Access **and** ID token |
| API can read it | Yes | Yes |
| BFF can read it | Not without parsing a token meant for the API | Yes, as a normal claim |

**Use the claim**: the BFF needs the same policy (ADR-0008). `roles` and `permissions` are restricted names, so the claim needs a URL prefix, and not an Auth0 domain ([Auth0](https://auth0.com/docs/secure/tokens/json-web-tokens/create-custom-claims)).

```js
exports.onExecutePostLogin = async (event, api) => {
  const roles = event.authorization?.roles ?? []; // free plan: event.user.app_metadata.roles ?? []
  api.idToken.setCustomClaim('https://booking.example/roles', roles);
  api.accessToken.setCustomClaim('https://booking.example/roles', roles);
};
```

The Action also runs when a refresh token is exchanged ([Auth0](https://auth0.com/docs/customize/actions/explore-triggers/signup-and-login-triggers/login-trigger)), so a role change arrives with the next refresh.

### Auth0: dashboard set-up

| Setting | Value |
|---|---|
| Application | Regular Web Application. Grants: Authorization Code and Refresh Token only. |
| Allowed Callback URLs | `http://localhost:4200/api/auth/callback` (Aspire), `http://localhost:8080/api/auth/callback` (docker-compose) |
| Allowed Logout URLs | `http://localhost:4200/`, `http://localhost:8080/`. The SDK sends the trailing slash (tested); whether Auth0 ignores a missing one is not confirmed. |
| API | An identifier (cannot be changed later), RS256, **Allow Offline Access** on, **Allow Skipping User Consent** on ([Auth0](https://auth0.com/docs/get-started/apis/api-settings)) |
| Access token lifetime | Default 24 hours ([Auth0](https://auth0.com/docs/secure/tokens/access-tokens/update-access-token-lifetime)). Shorter is safer but refreshes more often. |
| Google | Auth0's developer keys are for testing only: they break SSO and show Auth0's name. Create your own Google client, with redirect URI `https://<tenant domain>/login/callback` ([keys](https://auth0.com/docs/authenticate/identity-providers/social-identity-providers/devkeys), [Google](https://auth0.com/docs/authenticate/identity-providers/social-identity-providers/google)). |
| Production | A separate application: Auth0 says production URLs must not point to localhost ([Auth0](https://auth0.com/docs/get-started/applications/application-settings)). |

## Problems with the issue #11 decision

1. **"In-memory (ASP.NET Core's default cookie/session store)" is wrong.** By default nothing is stored on the server: the whole session, all three tokens included, is encrypted into the browser's cookie ([SDK docs](https://github.com/auth0/auth0-aspnetcore-authentication/blob/1.13.0/EXAMPLES.md#server-side-session-storage)). So "server-side refresh tokens" is not true by default either. RFC 10017 accepts both designs ([§6.1.2.3](https://www.rfc-editor.org/rfc/rfc10017.html#section-6.1.2.3)). To get what the issue describes, add an `ITicketStore` with `WithSessionStore`, over `IDistributedCache`: in memory now, Redis later without a code change.

2. **Rotating refresh tokens plus parallel requests can sign users out.**
   - The SDK's own comment on `GetAccessTokenAsync` says concurrent calls exchange the same refresh token and can trigger reuse detection, which ends the session ([source](https://github.com/auth0/auth0-aspnetcore-authentication/blob/1.13.0/src/Auth0.AspNetCore.Authentication/HttpContextExtensions.cs)). The automatic refresh has no lock either.
   - The SDK does save the rotated token, but the cookie handler writes the session only [when the response starts](https://github.com/dotnet/aspnetcore/blob/release/10.0/src/Security/Authentication/Cookies/src/CookieAuthenticationHandler.cs#L73), after the API has answered. Tested with a server-side store: a second request 500 ms later sent the same old refresh token, and the slower request then overwrote the newer one. **A server-side store alone does not fix this.**
   - Auth0's overlap period is off by default. While it lasts, the previous token may be reused and gets a new one; exchanging the second-to-last token still counts as a breach ([Auth0](https://auth0.com/docs/secure/tokens/refresh-tokens/configure-refresh-token-rotation)). Whether the overwritten "sibling" token keeps working is not confirmed.
   - Rotation, or binding the token to its sender, is required only for public clients. A confidential client's refresh token is already bound to its secret ([RFC 9700 §2.2.2](https://www.rfc-editor.org/rfc/rfc9700.html#section-2.2.2)).
   - **Recommendation, for you to decide:** use expiring, *non-rotating* refresh tokens. If you keep rotation, set an overlap longer than the slowest API response and test parallel requests on a real tenant first.

3. **The free plan has no role management.** Auth0's plan table lists it as "Not included" for Free ([pricing](https://auth0.com/pricing), read 2026-12-24). The way out is a role in `app_metadata`, Auth0's place for access information ([Auth0](https://auth0.com/docs/manage-users/user-accounts/metadata)), read by the same Action. The table also seems to give Free one tenant, so check that a separate test tenant is possible.

4. **The password grant in CI.** RFC 9700 says it MUST NOT be used. As a test-only exception it can work, but it gets a token straight for the API and **skips the BFF**: login, cookie, refresh and forwarding stay untested. Cover those with BFF tests against a stubbed Auth0 (`options.Backchannel` accepts a fake `HttpClient`) and one Playwright login. Give the grant its own application in the test tenant. It needs the Password grant type and a tenant Default Directory ([Auth0](https://auth0.com/docs/get-started/authentication-and-authorization-flow/resource-owner-password-flow/call-your-api-using-resource-owner-password-flow)).

The earlier research's number for "OAuth 2.0 for Browser-Based Applications", RFC 10017, is correct.

## Pitfalls

- **Wrong redirect URI in development.** The handler builds it from the request's scheme and host ([source](https://github.com/dotnet/aspnetcore/blob/release/10.0/src/Security/Authentication/Core/src/AuthenticationHandler.cs#L196)), and `proxy.conf.mjs` sets `changeOrigin: true`, so the BFF sees its own address, not `localhost:4200`. Add `xfwd: true` to the proxy (in the installed Vite 8.3.8 it sends `X-Forwarded-Host` and `-Proto`) and enable forwarded headers in the BFF, including `XForwardedHost`. Tested with those headers set by hand: the redirect URI becomes `http://localhost:4200/api/auth/callback`.
- **Middleware order.** `WebApplication` adds authentication by itself, ahead of your middleware ([source](https://github.com/dotnet/aspnetcore/blob/release/10.0/src/DefaultBuilder/src/WebApplicationBuilder.cs#L438)). Call `UseForwardedHeaders()`, `UseRateLimiter()`, `UseAuthentication()`, `UseAuthorization()` explicitly, in that order.
- **Production proxy.** Only loopback proxies are trusted by default ([Microsoft](https://learn.microsoft.com/aspnet/core/host-and-deploy/proxy-load-balancer)). Without the proxy's address in `KnownProxies`, the redirect URI becomes `http://`. The rate limiter needs the same fix.
- **Random ports.** The end-to-end tests pick a free `Web:Port`. Auth0 allows wildcards only in subdomains ([Auth0](https://auth0.com/docs/get-started/applications/wildcards-for-subdomains)), so a login test needs a fixed, registered port.
- **Localhost confirmation page.** Auth0 can show an extra prompt for loopback callbacks. Turn off "Non-Verifiable Callback URI End-User Confirmation" on the development application only ([Auth0](https://auth0.com/docs/secure/security-guidance/measures-against-app-impersonation)).
- **Failed refresh.** The SDK drops the refresh token but still forwards the expired access token (tested), so the API answers 401. Any rejection does this, a temporary 5xx or 429 included. The next request fires `OnMissingRefreshToken`; with the handler above, that ends the session (tested).
- **Cookie size**, if tokens stay in the cookie. Small test tokens gave 4,400 characters, already above the [4,050-character chunk](https://github.com/dotnet/aspnetcore/blob/release/10.0/src/Shared/ChunkingCookieManager/ChunkingCookieManager.cs#L40).
- **Data Protection keys** encrypt the cookie. In a container without a volume they are lost with it ([Microsoft](https://learn.microsoft.com/aspnet/core/security/data-protection/configuration/default-settings)). Harmless while sessions are in memory; persist and share them together with the session store.
- **Session lifetime.** The cookie default is 14 days, sliding. RFC 10017 suggests matching the refresh token's maximum lifetime ([§6.1.2.2](https://www.rfc-editor.org/rfc/rfc10017.html#section-6.1.2.2)).
- **Logout.** The SDK deletes the BFF cookie and calls `/v2/logout`, which ends Auth0's session but not Google's; that is normal ([Auth0](https://auth0.com/docs/authenticate/login/logout)).

## Implementation checklist

1. Decide problems 2 and 3: rotation or not, and where the admin role lives.
2. Auth0: create the API, the application, the Action and an admin user. Put the secrets in Infisical.
3. API: `AddJwtBearer`, fallback policy, `Admin` policy on `/operations/admin`. Test 401, 403 and 200 with locally signed tokens.
4. BFF: an options class for the `Auth0` section with `ValidateOnStart`, the SDK, the ticket store and the cookie settings.
5. BFF: forwarded headers, explicit middleware order, and `xfwd: true` in `proxy.conf.mjs`.
6. BFF: `/api/auth/login`, `/logout`, `/me`, and the CSRF header check.
7. BFF: the YARP transform, `DisableCookieRedirect()`, and the `Admin` policy on both error-simulation routes.
8. BFF tests with a stubbed Auth0: PKCE and redirect URI, stripped cookie, 401 not 302, refresh, parallel refresh.
9. Angular: session service, interceptor, guard on `/admin`, login link and logout form.
10. Existing tests: the admin end-to-end tests now need an admin session.
11. One Playwright login on a fixed port, then the password-grant test if it is still wanted.
12. Before deployment: `KnownProxies`, a shared session store, persisted Data Protection keys, own Google keys, a production application.

## Open questions

- Does a refresh token issued during the overlap still work after a sibling was issued? Needs a real tenant.
- Do all target browsers accept `Secure` cookies on `http://localhost`? Auth0's quickstart relies on it ([Auth0](https://auth0.com/docs/quickstart/webapp/aspnet-core)); Safari is not confirmed. HTTPS on the dev server avoids the question.
- Can the cookie use the `__Host-` prefix RFC 10017 suggests on `http://localhost`? Not confirmed. Use it at least in production.
- Does the Angular dev server pass `xfwd` through to Vite? Not confirmed: check the redirect URI after the change.
- Which API endpoints stay public (browsing services, say)? The fallback policy closes them all.

## Sources

- IETF: [RFC 10017](https://www.rfc-editor.org/rfc/rfc10017.html), [RFC 9700](https://www.rfc-editor.org/rfc/rfc9700.html)
- Auth0 SDK 1.13.0: [source](https://github.com/auth0/auth0-aspnetcore-authentication/tree/1.13.0), [examples](https://github.com/auth0/auth0-aspnetcore-authentication/blob/1.13.0/EXAMPLES.md), [reverse proxy FAQ](https://github.com/auth0/auth0-aspnetcore-authentication/blob/1.13.0/FAQ.md)
- Auth0 docs and pricing, Microsoft Learn (ASP.NET Core 10, YARP), Angular docs: linked at each claim
- [dotnet/aspnetcore, release/10.0](https://github.com/dotnet/aspnetcore/tree/release/10.0/src/Security/Authentication)
- Earlier research: `origin/research/oauth:docs/research/oauth.md`
