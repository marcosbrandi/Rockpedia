# Auth-Gateway integration contract

**Status:** Proposed integration analysis; browser authentication pattern requires owner approval.
**Date:** 2026-12-05
**Scope:** Rockpedia as an OIDC consumer of Auth-Gateway.

This document records the integration boundary and the unresolved browser-client decision. It does not authorize authentication code, package installation, client registration, token persistence, schema changes or migrations.

## 1. Responsibility boundary

### Auth-Gateway owns

- Central account authentication and upstream identity federation.
- OIDC issuer metadata, signing keys and protocol endpoints.
- Stable central identity: exact `iss` + `sub`.
- Global external-provider configuration and the per-client provider allowlist.
- Central account, issuer-session and refresh-grant policy.
- OIDC client registration and protocol-level scopes/audiences.

### Rockpedia owns

- Its own local application-user record, keyed by the validated Auth-Gateway `iss` + `sub` pair.
- Rockpedia roles, permissions, catalog-administration authorization and user-data ownership.
- Its own browser/application session if a BFF or token-mediating backend is selected.
- Validation of the access token at the Rockpedia API boundary when the API receives bearer tokens.
- Local account activation and the mapping from the central identity to Rockpedia's application profile.

Email and display name are profile attributes, not identity keys. Rockpedia must not auto-link or merge local users by email.

Auth-Gateway may reuse an existing OP browser session for SSO, but Rockpedia access is still evaluated independently for every authorization request. An authenticated central Account is not automatically authorized for this client. The complete SSO reuse, client authorization, code/token, refresh and logout sequence is defined in Auth-Gateway's [OIDC Authentication, Authorization and Session Lifecycle](https://github.com/marcosbrandi/Auth-Gateway/blob/foundation/identity-architecture/docs/architecture/oidc-authentication-authorization-lifecycle.md).

## 2. The unresolved Blazor WebAssembly decision

Rockpedia's accepted frontend technology is Blazor WebAssembly. This identifies where the UI runs; it does **not** decide how OAuth tokens or the browser session are handled.

The current Rockpedia target architecture describes the browser initiating Authorization Code + PKCE, while the Auth-Gateway analysis recommends a confidential Backend for Frontend (BFF) as the preferred browser pattern. Those statements are not yet a single approved integration design.

Blazor WebAssembly is a browser-based client for OAuth threat analysis. Running C# in WebAssembly does not make browser memory, browser storage or the application origin a confidential environment. The no-JavaScript rule does not change that security boundary.

Three patterns remain under consideration:

### Option A — Rockpedia-owned BFF (preferred security direction)

- Rockpedia's server-side API host also handles the OIDC confidential-client callback and browser session. This can be implemented as modules in the existing Rockpedia API host; it does not require a separate microservice by default.
- Authorization Code + PKCE and confidential-client authentication are handled server-side.
- Access and refresh tokens remain server-side. The browser receives only a Secure, HttpOnly, host-only Rockpedia session cookie.
- The Blazor WebAssembly client calls Rockpedia through the BFF/session boundary. The BFF invokes Rockpedia application use cases or forwards only explicitly supported API operations; it must not become a generic proxy.
- State-changing requests require a deliberate CSRF defense. CORS is not authorization and SameSite alone is not a complete CSRF defense.
- Rockpedia maps the authenticated central `iss` + `sub` to its local user and applies local roles and ownership rules.

**Trade-off:** strongest browser token isolation, but requires a server-side session, callback handling, cookie/CSRF design and a suitable same-origin or same-site hosting topology. HML/PRD topology remains a shared infrastructure decision and is not selected here.

### Option B — Token-mediating backend

- A Rockpedia server component handles the authorization-code exchange and retains refresh-token custody.
- The browser receives short-lived access tokens and calls the Rockpedia API directly.
- This reduces browser responsibility for the full OAuth lifecycle but still exposes access tokens to browser runtime code.

**Trade-off:** less API proxying than a BFF, but weaker token isolation. Must not be described as equivalent to a BFF.

### Option C — Blazor WebAssembly public OIDC client

- Blazor WebAssembly is registered as a public OIDC client.
- It performs Authorization Code + PKCE (S256) and calls the Rockpedia API using access tokens.
- No client secret can be embedded in the WASM bundle.
- Token storage, refresh-token policy, XSS exposure, audience/scope and revocation limitations require explicit approval and tests.

**Trade-off:** simplest fit for a static frontend, but weakest of the three patterns for protecting bearer tokens from malicious code executing in the application origin. Do not use Implicit flow or put refresh tokens in browser-readable persistent storage.

## 3. Protocol and authorization invariants

Regardless of the selected browser pattern:

1. Auth-Gateway is the only central identity issuer; Rockpedia does not implement Google/GitHub login itself.
2. Use Authorization Code + PKCE (S256) for browser-based authorization. A confidential BFF should also use PKCE.
3. Register exact redirect and post-logout redirect URIs. Never use wildcard redirect URIs.
4. ID Tokens are for the OIDC client and are not API bearer tokens.
5. Access tokens must have an explicit Rockpedia API audience. The API validates signature, exact issuer, audience, expiry and required protocol permissions.
6. The stable local identity key is the validated `iss` + `sub` pair. Never trust a client-supplied local user ID as the actor.
7. Auth-Gateway scopes do not replace Rockpedia business authorization. Rockpedia owns Admin, catalog maintenance, ratings, collection ownership and all business permissions.
8. Central account roles must not be used to represent Rockpedia roles.
9. Logout semantics must distinguish the Rockpedia local session, Auth-Gateway issuer session and other consumer sessions. Global logout/revocation propagation remains subject to the approved Auth-Gateway contract.
10. Browser session cookies, if used, require HTTPS, Secure, HttpOnly, host-only scope and a tested SameSite/callback strategy. State-changing requests require an explicit CSRF defense.

## 4. Required decisions before implementation

| ID | Decision | Current position |
|---|---|---|
| RPI-01 | Browser pattern | Open; BFF preferred for security |
| RPI-02 | BFF placement | If selected, first evaluate modules in the existing Rockpedia API host |
| RPI-03 | Frontend/API origin topology | Deferred to joint HML/PRD infrastructure architecture; DEV must use Aspire + Docker |
| RPI-04 | OIDC client type | Depends on RPI-01; confidential BFF or public WASM client |
| RPI-05 | Token format, audience, scopes and lifetimes | Follow Auth-Gateway token/session contract after approval |
| RPI-06 | Local session and logout mapping | Open; must align with central session/grant revocation |
| RPI-07 | Cookie, callback, CORS and CSRF behavior | Open; required if a server-side browser session is selected |
| RPI-08 | OIDC .NET libraries and JavaScript interop | Must be evaluated against the no-JavaScript policy before package selection |

## 5. Implementation gates

Do not implement production authentication until:

1. The owner selects the browser pattern for Rockpedia.
2. Auth-Gateway approves its OIDC token/session and client-registration contracts.
3. The client type, audience, scopes, redirect URIs and client authentication method are defined.
4. The browser origin, API/BFF topology and cookie/CSRF behavior are testable in the chosen environment.
5. The selected .NET libraries are reviewed for JavaScript interop, token storage and browser security implications.
6. An end-to-end proof of concept validates sign-in, API authorization, local-user mapping, logout and revocation behavior.

The first Rockpedia catalog read-only vertical slice can proceed without production authentication. User-owned data and catalog-administration writes must not be treated as secure until the approved identity integration is implemented and validated.

## 6. Central logout and revocation propagation

Rockpedia must distinguish central revocation from local session invalidation:

1. Auth-Gateway revokes the relevant central session/grant under its account and identity security policy.
2. Auth-Gateway sends a signed OIDC Back-Channel Logout notification to Rockpedia's registered HTTPS endpoint for affected client sessions.
3. Rockpedia validates issuer, signature, audience, logout event, time constraints and replay protection before acting.
4. Rockpedia resolves the notification to its own local session(s), marks them durably revoked and rejects subsequent requests. The browser cookie alone must never restore a revoked session.
5. Duplicate notifications are expected and must be idempotent. Rockpedia acknowledges success only after durable invalidation.

For a BFF, Rockpedia must keep a durable mapping between its local session and the validated central issuer, client audience, sid and subject. The OIDC sid identifies the Auth-Gateway OP user-agent/device session; it is not the Rockpedia local session ID or a client grant ID. The same issuer sid may be used by more than one OIDC client, but each Logout Token is addressed to one client through aud and must be resolved only against that client's local-session mapping. A session-scoped notification must not invalidate unrelated sessions; a subject-wide notification invalidates all local sessions for that subject and client. If both sid and sub are present, they must resolve consistently.

The standard Logout Token communicates that a session/subject must be logged out; it is not a custom security-event envelope. Rockpedia must not expect a reason such as account suspension or provider unlink in custom claims. Detailed central reasons remain in Auth-Gateway audit records.

If Rockpedia is unavailable, Auth-Gateway must retain and retry the notification while completing central revocation. If Rockpedia uses browser-held bearer access tokens, Back-Channel Logout cannot erase an already-issued token; the API must enforce the explicitly selected residual-validity/revocation strategy. Do not claim instantaneous logout for offline-validated self-contained tokens.

Auth-Gateway's logical ownership of Accounts, OP sessions, client assignments, consent, grants, refresh families and revocation delivery is documented in its [Logical Persistence Model and Transaction Invariants](https://github.com/marcosbrandi/Auth-Gateway/blob/foundation/identity-architecture/docs/architecture/logical-persistence-model.md). Rockpedia must not create shadow copies of these central records; it persists only its own local identity mapping and session state.

The end-to-end request, SSO reuse, per-client authorization, refresh and logout sequence is defined in Auth-Gateway's [OIDC Authentication, Authorization and Session Lifecycle](https://github.com/marcosbrandi/Auth-Gateway/blob/foundation/identity-architecture/docs/architecture/oidc-authentication-authorization-lifecycle.md). The OP-session sid lifecycle, client-grant separation and client-audience mapping are defined in Auth-Gateway's [OIDC Token, Session and Logout Contract](https://github.com/marcosbrandi/Auth-Gateway/blob/foundation/identity-architecture/docs/architecture/oidc-token-session-contract.md). The exact protocol, delivery, validation and residual-access requirements are defined in Auth-Gateway's [Consumer Logout and Revocation Contract](https://github.com/marcosbrandi/Auth-Gateway/blob/foundation/identity-architecture/docs/architecture/consumer-logout-and-revocation-contract.md). This proposal does not select BFF, JWT versus reference tokens, access-token lifetime or session topology.

## 7. Consent and Rockpedia authorization boundary

Auth-Gateway's user consent and OAuth scopes describe what Rockpedia's registered client may receive or do through the central authorization contract. They do not assign Rockpedia business roles.

- Rockpedia must request only the identity claims and API scopes needed for the current feature.
- A user approving a Rockpedia scope does not become a Rockpedia Admin, catalog editor or owner of any collection.
- Rockpedia roles, permissions, ownership and local account status remain application-owned records and are evaluated by Rockpedia on every protected operation.
- Removing a central client assignment, consent or grant blocks future central authorization/refresh according to Auth-Gateway policy. Rockpedia must also invalidate affected local sessions when notified through the validated revocation/logout contract.
- A valid local Rockpedia role cannot override a revoked central identity/session; likewise, central consent cannot override a missing or revoked local role.
- Consent records must not be copied into Rockpedia as a substitute for central grant state. Rockpedia may retain the minimum audit evidence needed for its own compliance, without treating that evidence as a live authorization decision.

The detailed separation of client assignment, user consent, grants and refresh-token families is specified in Auth-Gateway's [OIDC Authentication, Authorization and Session Lifecycle](https://github.com/marcosbrandi/Auth-Gateway/blob/foundation/identity-architecture/docs/architecture/oidc-authentication-authorization-lifecycle.md).

Rockpedia's local session also needs its own idle and absolute expiration. Neither a sliding cookie nor periodic background activity may keep it alive indefinitely. The BFF/API must reject a local session after its central grant/session is revoked or no longer eligible, and must not treat a still-present browser cookie as proof of current central authorization. Exact durations and token residual-validity behavior follow the approved central policy and Rockpedia's selected browser pattern; they are not fixed by this document.

## Related documents

- Auth-Gateway: [.NET OpenID Provider Library Evaluation](https://github.com/marcosbrandi/Auth-Gateway/blob/foundation/identity-architecture/docs/architecture/dotnet-oidc-library-evaluation.md)
- Auth-Gateway: [Browser Client Integration](https://github.com/marcosbrandi/Auth-Gateway/blob/foundation/identity-architecture/docs/architecture/browser-client-integration.md)
- Auth-Gateway: [OIDC Token, Session and Logout Contract](https://github.com/marcosbrandi/Auth-Gateway/blob/foundation/identity-architecture/docs/architecture/oidc-token-session-contract.md)
- Rockpedia: [Target Architecture](target-architecture.md)
- Rockpedia: [Solution Boundaries and Vertical Slices](solution-boundaries.md)
