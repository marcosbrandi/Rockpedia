# ADR-002: Authentication and application authorization boundary

- Status: Accepted
- Date: 2026-12-04

## Context

RockLib-V1 contains local ASP.NET Identity and JWT issuance. Rockpedia documentation describes Supabase Auth, but the inspected application code does not implement the full authentication and authorization model. AI-Gateway has its own evolving authentication work. Duplicating login implementations across applications would create security and maintenance drift.

## Decision

Authentication is provided by a separate Auth-Gateway project/service.

Auth-Gateway is responsible for:

- authenticating users and federating to supported external identity providers (initially Google and GitHub);
- maintaining the central identity and linked external identities;
- issuing standards-based OIDC tokens and publishing discovery/signing-key metadata;
- account-level authentication lifecycle and security.

Rockpedia is responsible for:

- its local application profile mapped to the stable Auth-Gateway subject;
- Rockpedia roles, permissions and catalog administration policy;
- ownership and access rules for ratings and personal collections;
- business-level authorization.

Auth-Gateway is not a shared application database and does not own Rockpedia roles or permissions. Rockpedia must not implement a second password/login system.

## Security constraints

- Use a mature OIDC implementation; do not hand-roll token or cryptographic protocol primitives.
- Browser authentication should use Authorization Code Flow with PKCE.
- Validate issuer, audience, signature, expiry and required claims/scopes.
- Link identities by stable provider subject, never by email equality alone.
- Do not store Auth-Gateway secrets or tokens in application-specific user records.
- Decide browser session/token storage and logout/revocation semantics during the Auth-Gateway integration design.

## Consequences

- Auth-Gateway is a prerequisite for production user authentication.
- Rockpedia can design its local profile and authorization model now, but production auth integration is deferred.
- Development-only test identity mechanisms must be explicitly isolated and must never be mistaken for production authentication.
