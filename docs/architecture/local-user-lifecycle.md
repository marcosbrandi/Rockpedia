# Rockpedia local-user lifecycle

**Status:** Owner-approved identity boundary, BFF selection, open registration through Auth-Gateway, automatic local provisioning as `User`/`Active`, initial Administrator bootstrap rule, and Rockpedia-local role/permission ownership; the genuinely open lifecycle items are listed in §12. Auth-Gateway authenticates; Rockpedia exclusively authorizes. Authentication integration and Rockpedia authorization are separate responsibilities.
**Date:** 2026-12-05
**Scope:** Rockpedia local application users, identity mapping, authorization and user-owned data.

This document records approved product/identity decisions and the remaining open lifecycle policies. It is not approval to create schema, migrations, endpoints or production authentication behavior before the final Auth-Gateway phase.

## 1. Responsibility boundary

Auth-Gateway owns central authentication, upstream federation, the central Account and its status, the stable OIDC issuer/subject pair (iss, sub), per-client access, issuer sessions, refresh grants and central revocation.

Rockpedia owns its local ApplicationUser profile and lifecycle state, Rockpedia roles and permissions, catalog-administration authorization, ratings, collection ownership, local suspension and local audit.

Successful OIDC authentication is necessary but does not grant every Rockpedia permission. The server must resolve the validated subject to a local user and enforce local state, roles, permissions and ownership on every protected operation.

## 2. Local identity key

Use the exact validated pair:
- Issuer: the exact trusted Auth-Gateway issuer identifier (iss).
- Subject: the opaque subject value (sub).

Enforce a database unique constraint over (Issuer, Subject). Do not normalize the opaque subject. Trust only the configured issuer and validated protocol result.

Email, display name, username and upstream provider identity are profile attributes, never identity keys. Do not auto-link or merge local users by email. Do not trust a client-supplied local user ID, role or ownership value.

The local database may use its own immutable user ID. Ratings and collection entries reference that ID; the server resolves it from the validated subject.

## 3. First sign-in and provisioning

### Proposed flow

1. Auth-Gateway authenticates the person and authorizes the registered Rockpedia client under its own client-access policy.
2. RockPedia validates the OIDC result at its server trust boundary through the selected RockPedia-owned confidential BFF.
3. Rockpedia extracts trusted iss and sub.
4. In one transaction, it looks up the exact (Issuer, Subject) mapping.
5. If a mapping exists, apply the local account-state rules in section 4.
6. If none exists, automatically provision the local profile under the owner-approved default below.
7. Record provisioning/denial as an auditable event. Never store tokens or full raw claim payloads.

### Owner-approved default

After Auth-Gateway has authenticated the person and authorized the RockPedia client, RockPedia automatically provisions a local profile for a previously unseen validated `(iss, sub)` identity. New accounts receive the `User` role and `Active` local status, except for the configured first-Administrator bootstrap described below. Auth-Gateway client access and RockPedia local provisioning remain separate gates; neither implies the other.

### Concurrency and retries

- Enforce unique (Issuer, Subject) in the database.
- Create the profile and identity mapping atomically.
- If first-login requests race, one insert wins; the other re-reads and uses the existing user.
- A retry after callback/network interruption resolves to the same local user.
- Never provision before the OIDC result and client authorization are validated.

## 4. Local account states

Keep Auth-Gateway central Account status separate from Rockpedia local-user status.

| Local state | Meaning | Behavior |
|---|---|---|
| Active | Local profile may use permitted features | Allow only after central authentication and local authorization |
| Pending | Local onboarding/approval is incomplete | Public endpoints and minimal onboarding/status flow only |
| Suspended | Rockpedia has locally blocked the profile | Deny protected Rockpedia operations even if central authentication succeeds |
| Deleted | Profile closed; retained as tombstone/anonymized record | Deny access; never silently recreate through first-login provisioning |

Owner-approved default: automatically provisioned users start as Active. Pending is not the default onboarding state; it remains available only for a future explicitly approved hold/approval flow. A Deleted identity must not be recreated by ordinary sign-in.

Central suspension/disablement is controlled by Auth-Gateway, not Rockpedia. Auth-Gateway must deny new authorization/refresh and propagate revocation under its approved contract. Rockpedia must invalidate or reject affected sessions when a valid revocation signal is received and respect any remaining access-token validity window.

Local suspension is independent: a Rockpedia administrator may suspend a profile without suspending the central Account or access to other applications.

## 5. Roles and permissions

- RockPedia has three effective access roles: `Admin`, `User` and `Visitor`.
- `Admin` and `User` are local roles assigned to authenticated local profiles. `Visitor` is the anonymous, read-only access role; it has no local profile or persisted role assignment.
- New authenticated users receive `User`, except when the initial Administrator bootstrap applies.
- RockPedia roles are local privileges. Never infer them from Auth-Gateway roles, provider groups, email domain, display name or client scopes.
- **Environment independence (owner clarification, 2027-01-01):** `Development`, `Testing` and `Production` are runtime environments, not application roles. A local `Admin` must receive the same Rockpedia permissions in every environment. Environment checks must never grant, revoke or substitute for the Admin role. Development-only switches/actors are temporary test scaffolding, not product authorization; every protected API operation must continue to enforce the authenticated local user's persisted role server-side.
- Role changes are server-side and authorized. Hiding UI actions is not authorization; the API is the security boundary.

### Initial administrator bootstrap — owner-approved

The first RockPedia Administrator is identified by one configured email address:

```json
{
  "Bootstrap": {
    "AdminEmail": "admin@example.com"
  }
}
```

During initial local-user provisioning, if no RockPedia Administrator exists and the validated Auth-Gateway identity carries the configured email address, RockPedia assigns that local profile the `Admin` role. All other newly provisioned authenticated profiles receive `User`.

The email is only the bootstrap selector; authentication and identity mapping still rely on the validated Auth-Gateway result and exact `(iss, sub)` pair. Do not link or merge existing local accounts by email. Do not accept a client-supplied role. After the first Administrator is established, ordinary sign-ins use the existing local role and do not promote users based on email.

Anonymous visitors have effective `Visitor` access and are not provisioned as local users.

This is a RockPedia-local bootstrap setting. It does not change Auth-Gateway's identity, OIDC, client-access or BFF contracts.
## 6. Profile claims and synchronization

Treat claims as data from a validated issuer, not authorization instructions.

- Issuer and Subject are immutable identity mapping fields.
- Email and display name are optional profile attributes.
- Missing email/display name must not prevent identity mapping unless a separate product rule requires it.
- Email need not be unique and must never be the local primary key.
- Initialize missing profile fields on first sign-in; preserve user-managed display names on later sign-ins.
- Email changes must not re-key, merge or transfer ownership.
- Do not trust upstream role/group claims for Rockpedia authorization.
- Store only needed claims; never persist raw tokens or complete claim payloads.

Profile precedence, editable fields and refresh policy remain open. Recommendation: initialize missing fields and then let the user manage a local display name.

## 7. Suspension, reactivation and closure

### Suspend
A Rockpedia administrator may suspend a local user with a required reason/reason code and audit event. Suspension blocks ratings, collection changes and catalog administration; invalidates local sessions where supported; and preserves user data. It does not suspend the central Auth-Gateway Account.

### Reactivate
Only an authorized Rockpedia administrator may reactivate a locally suspended user. Reactivation does not restore separately removed privileges or bypass current central authentication/client-access checks. Record actor, timestamp and reason.

### Delete / close
Do not hard-delete a local user by default. Ratings, collection entries and audit references must remain coherent.

Recommendation:
- Define a controlled closure operation only after product and retention requirements are settled.
- Retain a non-authenticating tombstone or anonymized profile as appropriate.
- Preserve referential integrity for ratings, collection entries and audit history.
- Remove/anonymize personal profile attributes under a defined privacy/retention policy.
- Do not free (Issuer, Subject) so ordinary sign-in silently creates a new account and bypasses prior suspension/deletion.
- Never cascade-delete ratings or collection entries as a side effect of profile closure.

Self-deletion, administrator closure, anonymization and retention duration are owner/product/legal decisions. No deletion semantics are approved here.

## 8. Identity changes and recovery

The (Issuer, Subject) mapping does not change when email, display name or upstream provider changes.

If Auth-Gateway legitimately changes issuer/subject, Rockpedia must not silently map the new identity to the old local user. Require an explicit, audited reassociation/recovery procedure with proof of control and authorization. Retain the old mapping as a non-authenticating historical record where policy permits.

Rockpedia does not manage upstream provider links. Users link/unlink providers in Auth-Gateway. Rockpedia users cannot change their local identity mapping by editing profile data or submitting another subject.

If the central identity is unlinked/disabled or the central Account is suspended, Auth-Gateway owns that decision and central grant/session revocation. Rockpedia responds to loss of valid authentication/revocation; it cannot override central identity state.

## 9. User-owned data and authorization

- Ratings and collection entries belong to the local ApplicationUser.
- Resolve the actor server-side from validated (iss, sub).
- Ignore/reject client-supplied UserId for ownership selection.
- A user may read/change only their own collection and rating, subject to product rules.
- Catalog maintenance remains administrator-only.
- Pending, Suspended and Deleted users cannot perform protected user-owned operations.
- Do not delete or transfer user-owned data because of identity unlinking, profile changes, suspension or role changes.
- Rating target (Title vs Release) and collection target (Title vs Release) remain separate domain decisions in domain-model.md.

## 10. Session and logout interaction

Rockpedia local session state is distinct from the Auth-Gateway issuer session and OAuth grant.

### If BFF is selected
- The browser cookie identifies only a Rockpedia local session.
- Persist a mapping from that local session to the validated issuer, registered client/audience, OIDC sid and subject. The sid identifies the Auth-Gateway OP user-agent/device session; it is not the Rockpedia local session ID, authorization grant or refresh-token family.
- A valid Back-Channel Logout notification must mark the mapped local session revoked in durable state.
- Every authenticated request must verify that the local session remains active; a cookie left in the browser must not restore a revoked session.
- Session-scoped logout must not invalidate unrelated local sessions. Subject-wide logout/account suspension must invalidate every mapped session for that subject and client.
- A local logout ends the Rockpedia session immediately and may request revocation of its own refresh token/grant under the approved policy; it does not automatically end the Auth-Gateway issuer session and does not require a Back-Channel Logout notification to Rockpedia itself.

### If token-mediating or public WASM is selected
- The API validates the access token and resolves the local profile on protected requests.
- A Back-Channel Logout notification cannot erase an access token already held by browser code.
- The API must use a bounded access-token lifetime and accept its residual validity window, or use an approved online introspection/session-status/revocation mechanism.
- Do not claim the browser/API is logged out merely because a back-channel endpoint accepted a notification.

### Notification processing
- Validate the signed Logout Token, exact issuer and client audience, required event/identifier claims, time constraints and replay protection.
- Resolve sessions only from trusted server-side mappings scoped to the exact validated issuer and this Rockpedia client/audience; never trust an unverified sid, sub or browser-supplied user ID.
- Use sid as the primary session selector. If the Logout Token also contains sub, verify that it matches the subject mapped to the selected local session.
- Process duplicate notifications idempotently and durably; acknowledge only after local invalidation is committed.
- If Rockpedia is unavailable, Auth-Gateway retries delivery. Central revocation proceeds independently, and any residual access-token window remains explicit.

The RockPedia-owned BFF browser pattern is owner-approved. Token format, residual validity and exact revocation/session behavior remain subject to the Auth-Gateway contract. The end-to-end authentication/authorization, SSO reuse and logout sequence is defined in Auth-Gateway's [OIDC Authentication, Authorization and Session Lifecycle](https://github.com/marcosbrandi/Auth-Gateway/blob/foundation/identity-architecture/docs/architecture/oidc-authentication-authorization-lifecycle.md). The proposed central sid semantics are defined in Auth-Gateway's OIDC token/session contract. The protocol and delivery requirements are specified in Auth-Gateway's [Consumer Logout and Revocation Contract](https://github.com/marcosbrandi/Auth-Gateway/blob/foundation/identity-architecture/docs/architecture/consumer-logout-and-revocation-contract.md) and [OIDC Token, Session and Logout Contract](https://github.com/marcosbrandi/Auth-Gateway/blob/foundation/identity-architecture/docs/architecture/oidc-token-session-contract.md).

## 11. Audit

At minimum, audit local profile provisioning, onboarding denial/completion, closure, suspension/reactivation, role grants/revocations, bootstrap completion/rejection, identity conflicts/reassociation and local session revocation where session inventory exists.

Events should include immutable event ID, UTC timestamp, event type/outcome, actor and target local IDs when available, correlation ID and controlled reason. Never store tokens, authorization codes, full claims or unnecessary personal data. Restrict audit access. Retention/export/integrity controls require a separate decision.

## 12. Decisions requiring owner approval

| ID | Decision | Recommendation | Status |
|---|---|---|---|
| RUL-01 | Default local onboarding | Automatic provisioning after Auth-Gateway client authorization for public Rockpedia | **Approved** |
| RUL-02 | Initial local state | Active for automatic provisioning; Pending is not the default onboarding state | **Approved** |
| RUL-03 | New user's local role | Ordinary User, except the one-time first-Administrator bootstrap in §5 | **Approved** |
| RUL-04 | Identity key | Unique exact (Issuer, Subject) | **Approved** |
| RUL-05 | Profile synchronization | Initialize missing fields; preserve user-managed display name | Open |
| RUL-06 | Local suspension | Rockpedia-only; deny local operations and preserve data | Proposed |
| RUL-07 | Reactivation authority | Authorized Rockpedia administrator, audited | Proposed |
| RUL-08 | Account closure/deletion | Controlled anonymization/tombstone; no default hard delete | Open |
| RUL-09 | User self-deletion | Decide product behavior and retention requirements | Open |
| RUL-10 | Local admin bootstrap | Configured `Bootstrap:AdminEmail` is only the one-time selector after validated Auth-Gateway authentication; identity remains exact `(iss, sub)`, with no email linking/merging or later promotion by email | **Approved** |
| RUL-11 | Identity reassociation | Explicit recovery; never auto-map changed subject/email | Proposed |
| RUL-12 | Audit retention | Define duration and privacy/operational controls | Open |

## 13. Implementation gates

The following gates govern production identity integration, authenticated user lifecycle and session behavior. They do not make Auth-Gateway responsible for authorization or a prerequisite for implementing Rockpedia's local roles, permissions and authorization policies. Do not enable production operations that require an authenticated identity until:
1. Auth-Gateway issuer, client-access, token and revocation contracts are approved for consumer use.
2. The owner-approved RockPedia BFF integration is implemented and its browser/session boundary is validated.
3. Automatic provisioning as `User`/`Active` and open registration through Auth-Gateway are implemented under the approved decisions above.
4. The genuinely open local-state/account-closure semantics in §12 (RUL-05–RUL-09, RUL-11 and RUL-12) are approved.
5. The approved `Bootstrap:AdminEmail` selector is implemented with the exact `(iss, sub)` identity boundary and one-time/no-email-linking safeguards in §5.
6. Profile claim mapping and user-editable fields are defined.
7. Local session invalidation and central logout/revocation are testable.
8. Tests cover first-login races/idempotency, identity conflicts, suspended/deleted users, privilege escalation, ownership and revocation.

A public read-only catalog slice may proceed independently. Ratings, collection writes and catalog administration must not be considered secure until these rules and Auth-Gateway integration are implemented and validated.

## Related documents

- [Canonical Music Catalog Domain](domain-model.md)
- [Auth-Gateway Integration Contract](auth-gateway-integration-contract.md)
- [Auth-Gateway OIDC Token, Session and Logout Contract](https://github.com/marcosbrandi/Auth-Gateway/blob/foundation/identity-architecture/docs/architecture/oidc-token-session-contract.md)
- [Auth-Gateway Registration and Consumer Client Access Policy](https://github.com/marcosbrandi/Auth-Gateway/blob/foundation/identity-architecture/docs/architecture/registration-and-client-access-policy.md)
- [Auth-Gateway Account Security Lifecycle Policy](https://github.com/marcosbrandi/Auth-Gateway/blob/foundation/identity-architecture/docs/architecture/account-security-lifecycle-policy.md)


## 14. Anonymous visitor and authentication entry experience — owner-approved (2026-12-06)

- Visitor is anonymous and has no persisted local profile, ApplicationUser row or Visitor role. Public browsing does not provision a local account.
- Anonymous access is read-only. Voting, public comments, personal collection operations, catalog-information reports and administrative operations require an authenticated local profile with the corresponding RockPedia permission.
- The RockPedia application provides Sign in and Register entry actions. They route through the RockPedia BFF into Auth-Gateway's hosted OIDC experience; RockPedia never collects provider credentials or stores local passwords.
- Registration is open through Auth-Gateway (owner decision, 2026-12-12). Which upstream providers Auth-Gateway enables is an Auth-Gateway usage/configuration decision; it does not reopen Rockpedia registration or change the local provisioning/role rules.
- Successful OIDC authentication is mapped to the local profile by exact validated `(iss, sub)`. New users receive ordinary User privileges, except for the one-time first-Administrator bootstrap in §5.
- The BFF is the selected browser integration from the beginning of the RockPedia architecture. The Blazor WebAssembly client receives no OAuth tokens; the BFF owns the server-side OIDC callback, token custody and RockPedia browser session.

This section records the approved product boundary and BFF selection, not implementation authorization. The Auth-Gateway BFF public package/API proposal remains provisional; validate the actual consumer integration and browser behavior before treating authentication as operational.
