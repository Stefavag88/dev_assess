# Clerk authentication implementation plan

**Goal.** Use Clerk for sign-in, an ASP.NET Core authentication cookie for the Blazor session, and Clerk JWT bearer authentication for the customer API.

**Scope.** The existing standalone .NET 10 API and Blazor WebAssembly projects stay independently runnable. Authentication applies to the existing customer endpoints. Clerk owns user accounts, passwords, and sign-in. Every authenticated user in the assessment's Clerk instance has the same customer permissions. Account provisioning, roles, tenancy, and a local user table are outside the assessment's current scope.

## How the requirements are met

| Assessment requirement | Credential | Where it is checked | Proof |
| --- | --- | --- | --- |
| Cookie authentication for the client | ASP.NET Core authentication ticket in an HTTP-only cookie | `GET /api/auth/session` and `POST /api/auth/logout` | A browser reload restores the Blazor principal through the session endpoint. A bearer token alone gets `401` from that endpoint. |
| JWT authentication for the API | A short-lived Clerk session JWT sent as `Authorization: Bearer <token>` | All five `/api/customers` routes | A valid JWT reaches the handler. A browser session cookie alone gets `401` on the customer API. |

The Blazor app asks the server for its authentication state because WebAssembly cannot read an HTTP-only cookie. A Clerk token is the input to the initial cookie exchange and the credential for customer requests. The app cookie and the Clerk token each have their own lifetime.

## Sign-in and startup

```mermaid
sequenceDiagram
    participant UI as Blazor WebAssembly
    participant Clerk as Clerk JavaScript SDK
    participant API as ASP.NET Core API
    UI->>Clerk: Mount sign-in and complete Clerk login
    UI->>Clerk: Get session JWT
    UI->>API: POST /api/auth/exchange with bearer JWT
    API-->>UI: 204 and Set-Cookie
    UI->>API: GET /api/auth/session with cookie
    API-->>UI: User ID, session ID, expiry, antiforgery token
    UI->>Clerk: Get current JWT for customer request
    UI->>API: GET /api/customers with bearer JWT
    API-->>UI: Customer page
```

1. On first load or reload, the client calls `GET /api/auth/session` with browser credentials included. A successful response sets the Blazor principal using the cookie-authenticated identity. While the request is pending, the UI shows a loading state.
2. If the session endpoint returns `401` and Clerk has an active session, the client attempts one bearer-to-cookie exchange, then reads the session endpoint again. Without an active Clerk session it shows sign-in. A network failure leaves a retryable error state.
3. An interactive sign-in uses Clerk's sign-in component. After Clerk reports an active session, the client exchanges a fresh JWT and reads back the cookie-backed session before rendering the signed-in shell.
4. When Clerk becomes ready, compare its user and session IDs to those from the app cookie before making customer requests. If they differ, clear customer state and replace the app cookie through a new exchange for the current Clerk session. A Clerk SDK initialization failure can leave the existing cookie session visible while customer calls remain unavailable.
5. If Clerk explicitly reports that the user signed out, clear customer state and attempt app-cookie sign-out. If the server is unreachable, the UI stays signed out and the app ticket expires at its configured limit.

## API contracts

Register named schemes `ClerkBearer` and `BrowserSession`. Give each an authorization policy that selects only that scheme. Apply the bearer policy to the customer group and exchange endpoint, and the cookie policy to session and logout. Treat unauthenticated API calls as `401` and authenticated authorization failures as `403` without redirects. Use the existing Problem Details pipeline for response bodies and tracing.

| Endpoint | Accepted credential | Success | Relevant failure |
| --- | --- | --- | --- |
| `POST /api/auth/exchange` | Clerk bearer JWT | `204`, sets or replaces the app cookie | `401` for missing or invalid JWT |
| `GET /api/auth/session` | App cookie | `200` with `userId`, `sessionId`, `expiresAtUtc`, and `csrfToken` | `401` for missing, expired, or invalid cookie |
| `POST /api/auth/logout` | App cookie and `X-Epsilon-CSRF` header | `204`, expires the app cookie | `401` without an authenticated session. `400` for a missing or invalid antiforgery token. |
| `GET`, `POST`, `PUT`, `DELETE /api/customers…` | Clerk bearer JWT | Existing CRUD response | `401` for missing or invalid JWT. Existing validation and resource errors still apply to authenticated calls. |

Send `Cache-Control: no-store` on session responses. Use `GET /api/auth/session` to generate the request antiforgery token with `IAntiforgery.GetAndStoreTokens`; the browser receives the antiforgery cookie and the client reads the matching request token from the response. Require explicit antiforgery validation on logout before calling `SignOutAsync`. Exchange uses an explicit bearer header, and the existing CORS allowlist constrains browsers that can make credentialed requests.

## Clerk token verification

- Use a dedicated Clerk application for the assessment. Configure the default Clerk session token with `"aud": "epsilon-customer-api"` in the Clerk dashboard. This keeps the default session claims, including `sub` and `sid`, available through `getToken()`. Check a token from the configured instance before implementing the protected endpoints. [Customize a Clerk session token](https://clerk.com/docs/guides/sessions/customize-session-tokens) · [Clerk session claims](https://clerk.com/docs/guides/sessions/session-tokens)
- Use `AddJwtBearer` with an explicitly configured Clerk HTTPS issuer and expected audience. Validate the signature, issuer, audience, expiration, and not-before time. Start with five seconds of server clock skew. Require `sub`, `sid`, and an `azp` value that exactly matches a configured HTTPS frontend origin. Reject pending sessions and any explicit session status other than active. Keep inbound claim names unchanged. [ASP.NET Core JWT bearer configuration](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/configure-jwt-bearer-authentication?view=aspnetcore-10.0) · [Clerk JWT verification](https://clerk.com/docs/guides/sessions/manual-jwt-verification)
- Use Clerk's HTTPS discovery metadata when it reports the configured issuer and its public signing keys. Verify the discovery and key URLs for the assessment instance during setup. If discovery does not match, use the instance's documented HTTPS JWKS endpoint with cached, refreshable keys and explicit issuer validation. Exercise refresh after a signing-key change. The API needs public keys for this flow. [Clerk discovery metadata](https://clerk.com/docs/guides/configure/auth-strategies/oauth/device-authorization-grant) · [Clerk public signing keys](https://clerk.com/docs/guides/sessions/manual-jwt-verification)
- Keep bearer token extraction on the Authorization header. Leave cookie parsing to the cookie scheme. Use a generic bearer challenge with `IncludeErrorDetails` disabled. Logs can include existing request and trace identifiers. Credentials, cookie values, and JWT claims stay out of request logs.

## Browser session and logout

- Issue the cookie with `SignInAsync` and the explicit `BrowserSession` scheme. Build the cookie principal from the verified Clerk user ID and session ID. The ticket contains those identifiers and its expiry, with the original Clerk JWT kept out of the ticket.
- Use a host-only `__Host-Epsilon.Session` cookie with `Secure`, `HttpOnly`, `Path=/`, and `SameSite=Lax`. Start with a 15-minute absolute ticket lifetime and sliding expiration disabled. Before relying on cached Blazor authentication state for a customer action, check `expiresAtUtc`; if it has passed, repeat the session restore and exchange flow. Persist and share the ASP.NET Core Data Protection key ring when deployment uses multiple API instances or needs sessions to survive restarts. [ASP.NET Core cookie authentication](https://learn.microsoft.com/en-us/aspnet/core/security/authentication/cookie?view=aspnetcore-10.0)
- On logout, send the cookie and the session endpoint's request token to `POST /api/auth/logout`, then sign out of Clerk through its JavaScript SDK. Clear the in-memory principal, token references, and customer state. Treat a cookie-side `401` as an already-ended app session. If either sign-out operation fails, clear local UI state and show a retry path before reporting that sign-out is complete. Disable automatic re-exchange while a Clerk sign-out attempt remains unresolved. [ASP.NET Core antiforgery tokens](https://learn.microsoft.com/en-us/aspnet/core/security/anti-request-forgery?view=aspnetcore-10.0)
- The app ticket expires independently of Clerk. App sign-out removes the browser's app cookie. A copy of a stateless ticket can still be valid until it expires. An external Clerk revocation may leave the browser's app cookie valid until the client observes the change or the ticket expires. Bearer verification is local and a previously issued JWT may remain valid until its short expiry. Keep customer data behind the bearer policy throughout.

## Blazor integration

- Add a small JavaScript module under `EpsilonWebApp.Client/wwwroot` to load Clerk with its publishable key, mount and unmount the sign-in component, report session changes, return the current token, and sign out. Wrap the module with `IJSRuntime`. Add a Blazor `AuthenticationStateProvider` whose principal comes from `/api/auth/session`. [Clerk JavaScript quickstart](https://clerk.com/docs/js-frontend/getting-started/quickstart) · [Clerk JavaScript session methods](https://clerk.com/docs/js-frontend/reference/objects/session)
- Use one client service for auth endpoints with `BrowserRequestCredentials.Include`; the exchange also attaches a Clerk token. Use a separate customer API client that attaches a fresh token to requests for the configured API origin and omits ambient cookies. Keep JWTs in memory and ask Clerk for a token when needed. [Blazor request credentials](https://learn.microsoft.com/en-us/aspnet/core/blazor/call-web-api?view=aspnetcore-10.0) · [Clerk cross-origin requests](https://clerk.com/docs/guides/development/making-requests)
- If an API read gets a token-related `401`, ask Clerk for a fresh token and retry that read once. For a failed write, surface the failure and let the user retry explicitly so create, update, and delete requests are never replayed automatically. A lost or mismatched Clerk session clears customer state before any further customer request.
- Serialize cookie exchange and logout calls so a late exchange cannot replace a cookie after logout. Discard session or customer responses that finish after the client has switched Clerk sessions.

## Configuration and local run

| Location | Setting | Development value or source |
| --- | --- | --- |
| Blazor client public configuration | `Clerk:PublishableKey` | Assessment Clerk development publishable key |
| Blazor client public configuration | `Api:BaseUrl` | `https://localhost:7234` |
| API configuration | `Clerk:Issuer` | Exact Clerk Frontend API issuer URL |
| API configuration | `Clerk:Audience` | `epsilon-customer-api` |
| API configuration | `Clerk:AuthorizedParties` | `https://localhost:7034` |
| API configuration | `Clerk:UseDirectJwks` | Defaults to `false`. Set to `true` if the Clerk instance needs direct public JWKS retrieval. |
| API configuration | `Cors:AllowedOrigins` | `https://localhost:7034` for authenticated development |
| API configuration | `ConnectionStrings:DefaultConnection` | Existing SQL Server connection string from user secrets or environment |

Use the existing HTTPS launch profiles. From the repository root, start the two processes in separate terminals:

```powershell
dotnet run --project EpsilonWebApp/EpsilonWebApp.Api --launch-profile https
dotnet run --project EpsilonWebApp.Client --launch-profile https
```

Use the same `localhost` hostname and HTTPS scheme for both projects. Different ports make them cross-origin, so the browser must include credentials for the cookie calls. For an HTTPS deployment, use same-site frontend and API hosts under the same registrable domain or a same-origin reverse proxy. Set the exact frontend origin in both the Clerk authorized-party allowlist and CORS. Keep credentialed CORS restricted to those origins. Public client configuration carries the publishable key. Any server secret belongs in server-side configuration and out of tracked settings.

## Implementation and verification sequence

Each backend endpoint or policy change ships with its own tests. Start from a clean commit of the current result-to-HTTP refactor. Keep SQL Server as the production provider and reuse the existing SQLite test host.

1. **Protect the customer routes.** Centrally pin the ASP.NET Core JWT bearer package to the solution's .NET 10 patch level. Add bearer registration, Clerk options validation, and the bearer-only customer policy. Introduce signed test JWTs with a test issuer and test signing keys supplied to the existing test host. Update customer and observability test clients to authenticate as needed. Keep tests independent of live Clerk. Verify all five routes return `401` without a token and valid tokens preserve the existing CRUD results. Cover wrong issuer, audience, signature and authorized party, missing claims, expired and not-yet-valid tokens, and pending sessions.
2. **Add the cookie exchange.** Register the named cookie scheme and implement `POST /api/auth/exchange`. Test issuance from a valid token, rejection of a missing or invalid token, cookie flags, and the absence of the bearer JWT in the response payload. Verify the issued cookie alone still gets `401` on customer routes.
3. **Add session lookup.** Implement cookie-only `GET /api/auth/session` and issue the paired antiforgery tokens. Test restoration with the app cookie, `401` for bearer-only, missing, tampered, and expired credentials, and the no-store response.
4. **Add logout.** Implement cookie-only `POST /api/auth/logout` with explicit antiforgery validation. Test legitimate sign-out, rejection without a valid request token, the response that expires the browser cookie, and a `401` on the next session lookup with the browser's updated cookie jar.
5. **Wire Blazor to Clerk and both credentials.** Implement the JavaScript bridge, Blazor authentication state, and the auth and API client services. Check login, reload, switching users, token expiry, a retryable network failure, and logout in the browser. Confirm the sign-in page can mount and unmount its widget and authenticated customer requests carry only the intended credential.
6. **Run the assessment acceptance check.** Run `dotnet test EpsilonWebApp.sln` and `dotnet build EpsilonWebApp.sln`. In a real browser connected to the assessment Clerk development instance, prove cookie-only session restoration, both cross-scheme rejections, successful JWT-authenticated CRUD, and logout followed by a signed-out reload. Verify the live issuer, audience, authorized party, and public-key discovery configuration using a development token.

## Requirements traceability

1. A reviewer can reproduce sign-in with the documented HTTPS configuration and an assessment Clerk account.
2. Blazor's restored identity comes from the ASP.NET Core cookie, and customer API authentication comes from the Clerk bearer header.
3. Every protected route has tests for its accepted credential and at least one rejected credential. Authentication failures use the existing API error format.
4. Automated tests run with the local SQLite test fixture and test signing keys. Live Clerk verification is a separate browser acceptance check.

[Assessment requirements](https://github.com/epsSilo/DevAssessment/blob/master/README.md) · [ASP.NET Core named authentication schemes](https://learn.microsoft.com/en-us/aspnet/core/security/authorization/authorize-with-a-specific-scheme?view=aspnetcore-10.0)
