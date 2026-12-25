# Sign-in: Auth0, with the BFF as the OAuth client and no token in the browser

A user signs in at Auth0 through the OpenID Connect authorization code flow with PKCE. The BFF is the confidential client: it holds the client secret, keeps the session and its tokens on the server, and swaps the session cookie for the access token on every call it forwards. The API validates that token and decides what the user may do. Refines the decision on GitHub issue #11.

## Considered options

- **Tokens in the web app** (Auth0's Angular SDK): rejected. A script injected into the page could steal them, and no browser storage prevents that.
- **The session in the cookie** (the SDK's default): rejected. The tokens would travel to the browser, encrypted, in a cookie large enough to be split.
- **Rotating refresh tokens**: rejected. Parallel calls can send the same refresh token, which Auth0 can take for theft and end the session. Rotation is required only for clients without a secret; ours expire instead.

## Consequences

- The BFF keeps state. Sessions are in memory, so a restart signs everyone out. Before the first deployment they need a shared store, the Data Protection keys that encrypt them need to be persisted, and the proxy in front must be added to `KnownProxies`.
- Every endpoint of the API asks for a signed-in user unless it says `AllowAnonymous`; `AuthenticationTests` holds the list of open ones.
- Every call to the BFF's `/api` carries an `X-CSRF` header, besides the `SameSite=Strict` cookie, which does not stop another subdomain of the same site.
- Auth0 is named only in `ui/bff/Auth/` and the API's `Authentication.cs`, never in a module, so changing who issues the tokens touches those two places.
- Tests never call Auth0: the BFF's run against a fake one, the API's sign their own tokens. What the real tenant does, such as its callback addresses, is only seen by signing in.
