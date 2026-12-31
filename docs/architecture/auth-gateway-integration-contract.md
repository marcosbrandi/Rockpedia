# Auth-Gateway integration contract

**Status:** Owner-approved integration architecture; BFF is selected for RockPedia. Detailed package/API, deployment and protocol contracts remain subject to validation.
**Date:** 2026-12-05
**Scope:** Rockpedia as an OIDC consumer of Auth-Gateway.

This document records the owner-approved BFF integration boundary for RockPedia. The selection is an architectural decision, not authorization to implement authentication code, install packages, register an OIDC client, persist tokens, create schema or run migrations.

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

## 2. Selected browser integration — Rockpedia-owned BFF

Rockpedia's accepted frontend technology is Blazor WebAssembly. This identifies where the UI runs; it does **not** decide how OAuth tokens or the browser session are handled.

The owner selected a Rockpedia-owned confidential Backend for Frontend (BFF) as the required browser integration from the beginning of the project. Blazor WebAssembly remains the presentation client; it is not an OAuth public client and does not receive access, refresh or ID tokens.

Blazor WebAssembly is a browser-based client for OAuth threat analysis. Running C# in WebAssembly does not make browser memory, browser storage or the application origin a confidential environment. The no-JavaScript rule does not change that security boundary.

The selected pattern has these responsibilities:

- Rockpedia's server-side API host also handles the OIDC confidential-client callback and browser session. This can be implemented as modules in the existing Rockpedia API host; it does not require a separate microservice by default.
- Authorization Code + PKCE and confidential-client authentication are handled server-side.
- Access and refresh tokens remain server-side. The browser receives only a Secure, HttpOnly, host-only Rockpedia session cookie.
- The Blazor WebAssembly client calls Rockpedia through the BFF/session boundary. The BFF invokes Rockpedia application use cases or forwards only explicitly supported API operations; it must not become a generic proxy.
- State-changing requests require a deliberate CSRF defense. CORS is not authorization and SameSite alone is not a complete CSRF defense.
- Rockpedia maps the authenticated central `iss` + `sub` to its local user and applies local roles and ownership rules.

This choice deliberately excludes token-mediating and public-WASM-client alternatives for RockPedia's initial architecture. The BFF should first be evaluated as modules in the existing RockPedia API host; a separate microservice is not assumed. The exact placement remains subject to the target solution composition.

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
| RPI-01 | Browser pattern | **Owner-approved: RockPedia-owned confidential BFF** |
| RPI-02 | BFF placement | Existing RockPedia API host is the preferred first option; confirm during solution composition |
| RPI-03 | Frontend/API origin topology | Deferred to joint HML/PRD infrastructure architecture; DEV must use Aspire + Docker |
| RPI-04 | OIDC client type | Confidential server-side OIDC client; exact client-authentication method follows the validated Auth-Gateway contract |
| RPI-05 | Token format, audience, scopes and lifetimes | Follow Auth-Gateway token/session contract after approval |
| RPI-06 | Local session and logout mapping | Open; must align with central session/grant revocation |
| RPI-07 | Cookie, callback, CORS and CSRF behavior | Open; required if a server-side browser session is selected |
| RPI-08 | OIDC .NET libraries and JavaScript interop | Must be evaluated against the no-JavaScript policy before package selection |

## 5. Implementation gates

Do not implement production authentication until:

1. Auth-Gateway's OIDC token/session, client-access and registration contracts are approved for consumer use.
2. The RockPedia OIDC client, audience, scopes, exact redirect/post-logout URIs and confidential-client authentication method are registered and documented.
3. The BFF placement, browser/API origin topology, cookie policy and CSRF behavior are defined for DEV and later environments.
4. The selected .NET libraries and AuthGateway.Bff integration surface are validated against the no-custom-JavaScript policy.
5. A real-browser Blazor WebAssembly integration validates anonymous browsing, login challenge/callback, local-user mapping, session retrieval, CSRF-protected writes, local logout and central revocation.
6. Only after these checks may protected writes be treated as production-secure.

The BFF integration boundary is part of RockPedia's initial solution architecture; do not build a temporary public-WASM authentication path and plan to replace it later. Anonymous catalog browsing may work before the real issuer is available, but authenticated features must remain unavailable or clearly disabled until the BFF flow is implemented and validated.

## 6. Central logout and revocation propagation

Rockpedia must distinguish central revocation from local session invalidation:

1. Auth-Gateway revokes the relevant central session/grant under its account and identity security policy.
2. Auth-Gateway sends a signed OIDC Back-Channel Logout notification to Rockpedia's registered HTTPS endpoint for affected client sessions.
3. Rockpedia validates issuer, signature, audience, logout event, time constraints and replay protection before acting.
4. Rockpedia resolves the notification to its own local session(s), marks them durably revoked and rejects subsequent requests. The browser cookie alone must never restore a revoked session.
5. Duplicate notifications are expected and must be idempotent. Rockpedia acknowledges success only after durable invalidation.

For a BFF, Rockpedia must keep a durable mapping between its local session and the validated central issuer, client audience, sid and subject. The OIDC sid identifies the Auth-Gateway OP user-agent/device session; it is not the Rockpedia local session ID or a client grant ID. The same issuer sid may be used by more than one OIDC client, but each Logout Token is addressed to one client through aud and must be resolved only against that client's local-session mapping. A session-scoped notification must not invalidate unrelated sessions. Subject-wide notification is allowed only when the confidential client registration explicitly permits sub-only logout; if both sid and sub are present, they must resolve consistently. The current Auth-Gateway BFF package candidate requires sid for this confidential-client integration and does not support subject-only Logout Tokens.

The standard Logout Token communicates that a session/subject must be logged out; it is not a custom security-event envelope. Rockpedia must not expect a reason such as account suspension or provider unlink in custom claims. Detailed central reasons remain in Auth-Gateway audit records.

If Rockpedia is unavailable, Auth-Gateway must retain and retry the notification while completing central revocation. If Rockpedia uses browser-held bearer access tokens, Back-Channel Logout cannot erase an already-issued token; the API must enforce the explicitly selected residual-validity/revocation strategy. Do not claim instantaneous logout for offline-validated self-contained tokens.

Auth-Gateway's logical ownership of Accounts, OP sessions, client assignments, consent, grants, refresh families and revocation delivery is documented in its [Logical Persistence Model and Transaction Invariants](https://github.com/marcosbrandi/Auth-Gateway/blob/foundation/identity-architecture/docs/architecture/logical-persistence-model.md). Rockpedia must not create shadow copies of these central records; it persists only its own local identity mapping and session state.

The end-to-end request, SSO reuse, per-client authorization, refresh and logout sequence is defined in Auth-Gateway's [OIDC Authentication, Authorization and Session Lifecycle](https://github.com/marcosbrandi/Auth-Gateway/blob/foundation/identity-architecture/docs/architecture/oidc-authentication-authorization-lifecycle.md). The OP-session sid lifecycle, client-grant separation and client-audience mapping are defined in Auth-Gateway's [OIDC Token, Session and Logout Contract](https://github.com/marcosbrandi/Auth-Gateway/blob/foundation/identity-architecture/docs/architecture/oidc-token-session-contract.md). The exact protocol, delivery, validation and residual-access requirements are defined in Auth-Gateway's [Consumer Logout and Revocation Contract](https://github.com/marcosbrandi/Auth-Gateway/blob/foundation/identity-architecture/docs/architecture/consumer-logout-and-revocation-contract.md). The BFF pattern is selected for RockPedia. JWT versus reference tokens, access-token lifetime and exact session topology remain governed by the validated Auth-Gateway contracts and joint deployment architecture.

The current Auth-Gateway BFF package candidate additionally requires JOSE `typ=logout+jwt`, a bounded `iat` (five-minute maximum age, 30-second future/clock skew), an empty backchannel-logout event object and absence of `nonce`. Replay-marker insertion and matching issuer/client/sid/optional-subject revocation are atomic; duplicate valid deliveries are idempotent. Treat these as package compatibility requirements when RockPedia adopts it.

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


## 8. Owner decision — RockPedia selects the BFF pattern (2026-12-06)

The RockPedia owner has explicitly approved using a **RockPedia-owned server-side BFF from the beginning**, integrated with Auth-Gateway. This resolves the consumer browser-pattern selection for RockPedia:

- RockPedia will not implement a Blazor WebAssembly public OIDC client or expose bearer tokens to the browser.
- The RockPedia server/API host is the initial preferred location for BFF modules; this does not require a separate BFF microservice. Final composition and same-origin hosting topology remain implementation/architecture validation items.
- The BFF handles the OIDC Authorization Code + PKCE relying-party flow and confidential-client code redemption on the server.
- Browser authentication uses a secure RockPedia session cookie; tokens and client credentials remain server-side.
- Auth-Gateway remains the central identity issuer and authentication authority. RockPedia owns its local profile, roles, permissions, authorization and consumer BFF session.
- The local user identity is resolved from the validated exact `(iss, sub)` pair. Email is not an identity key and must not trigger automatic account linking.
- Anonymous visitors may browse without a local account. Authentication is required for registered-user capabilities.
- Auth-Gateway-hosted login is the intended sign-in experience. RockPedia may provide sign-in/registration entry actions, but does not collect provider credentials or implement a separate local-password system.

This owner decision supersedes the open choice among browser patterns in RPI-01 and the dependent client-type choice in RPI-04. It does **not** approve or freeze the proposed `AuthGateway.Bff` NuGet API, authorize package installation, finalize client registration/scopes/audience, or resolve all cookie, CSRF, logout, revocation and deployment details. Open registration through Auth-Gateway was decided separately by the owner on 2026-12-12; enabled upstream providers are an Auth-Gateway usage/configuration decision.

### Remaining joint validation gates

1. Validate the proposed AuthGateway.Bff API against a compiled RockPedia sample before adopting package method names or DTOs.
2. Prove Blazor WebAssembly browser requests, credential inclusion and antiforgery handling with no custom JavaScript unless a separately approved exception is necessary.
3. Select exact client registration, confidential-client authentication method, redirect/callback URIs, audience, scopes and token policy.
4. Define RockPedia BFF persistence ownership, durable session/ticket storage, Data Protection key management and local session lifetime.
5. Validate Secure, HttpOnly, host-only cookie behavior, SameSite/callback behavior, CSRF defenses and same-origin DEV/HML/PRD topology.
6. Align local logout, RP-Initiated Logout, Back-Channel Logout, session invalidation and token revocation with the current Auth-Gateway contract.
7. Complete real-browser end-to-end tests; the isolated Auth-Gateway POC's HTTP smoke tests are not a substitute for this validation.
8. Configure and validate the RockPedia OIDC client for the owner-approved open-registration policy. Enabled upstream providers are an Auth-Gateway usage/configuration decision and do not reopen Rockpedia registration.

The decision is architectural and does not authorize implementation, schema/migrations, package installation, client registration or production rollout.
