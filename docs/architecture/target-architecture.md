# Target architecture

## 1. Purpose and scope

The repository consolidates useful domain concepts, engineering patterns and reusable implementation ideas from:

- `RockLib-V1`
- `RockLibNew`
- `RockLibV2`
- `Rockpedia`

This is a deliberate redesign, not a mechanical merge. Existing code is reference material. It must be reviewed against the target decisions before reuse.

The repository, solution and default root namespace are `Rockpedia`. All projects should use `Rockpedia` as their root namespace unless a documented architectural reason justifies an exception. Project-specific subnamespaces should reflect their responsibility (for example, `Rockpedia.Domain`, `Rockpedia.Application` and `Rockpedia.Api`).

## 2. Accepted platform decisions

| Area | Decision | Status |
|---|---|---|
| Runtime | .NET 11 / C# 15 | Accepted |
| Backend | ASP.NET Core Minimal API | Accepted |
| Data store | PostgreSQL with EF Core | Accepted |
| Application shape | Modular monolith, organized by vertical slices | Accepted |
| Frontend | Blazor WebAssembly; hosting location deferred to shared HML/PRD architecture | Accepted (technology) |
| UI component library | MudBlazor as the standard component library | Accepted |
| JavaScript policy | No JavaScript by default or as a project implementation dependency; consider an exception only when no viable Blazor/.NET alternative exists and the owner explicitly approves it | Accepted |
| Home page | Statistics dashboard over the Rockpedia catalog, with interactive drill-down into the underlying records | Accepted |
| Backend runtime | Dockerized ASP.NET Core API | Accepted (container runtime); HML/PRD hosting deferred |
| DEV orchestration/runtime | .NET Aspire mandatory; all application and infrastructure workloads run in Docker | Accepted |
| HML/PRD orchestration | To be decided jointly across AI-Gateway, Auth-Gateway and Rockpedia | Deferred |
| Container registry | To be decided as part of shared HML/PRD infrastructure | Deferred |
| CI/CD | To be designed jointly with shared HML/PRD infrastructure | Deferred |
| Identity | Separate Auth-Gateway service/project; no independent Rockpedia authentication implementation | Accepted |
| Database isolation | Separate database and database user per application on the shared PostgreSQL server | Accepted |

HML and PRD hosting, domains, container registry, reverse proxy, CI/CD and deployment topology are intentionally not decided in this project independently. They will be designed together across AI-Gateway, Auth-Gateway and Rockpedia. No VPS, GitHub Pages or production deployment target is approved by this architecture.

## 3. Logical solution boundaries

The following is a logical boundary map, not a mandate to create one project per box. Project count should remain proportional to actual dependency and deployment boundaries.

```mermaid
flowchart TB
    Web[Blazor WebAssembly]
    UI[Reusable Razor UI]
    Contracts[Application Contracts]
    API[ASP.NET Core Minimal API]
    App[Application / Vertical Slices]
    Domain[Domain Model]
    Infra[Infrastructure]
    DB[(PostgreSQL)]
    Auth-Gateway[Auth-Gateway - external identity provider]

    Web --> UI
    Web --> Contracts
    Web -->|HTTPS / OIDC client| Auth-Gateway
    Web -->|HTTPS API| API
    API --> App
    App --> Domain
    App --> Contracts
    API --> Infra
    Infra --> Domain
    Infra --> DB
    API -->|JWT validation / metadata| Auth-Gateway
```

### Responsibilities

- **Domain:** business concepts, invariants and domain behavior. No ASP.NET Core, EF Core, Blazor or provider SDK dependencies.
- **Application:** use cases, orchestration, validation, authorization requirements and application-facing ports. Organized by feature/vertical slice. Commands, queries and results are application models, not automatically HTTP contracts.
- **Contracts:** explicit public HTTP request/response contracts shared at API boundaries where useful. API maps these to Application inputs and outputs; do not expose EF entities or make internal use-case models the public API by default.
- **Infrastructure:** EF Core persistence, PostgreSQL mappings and external adapters. Implement application ports.
- **API:** HTTP composition root, endpoint mapping, authentication/authorization integration, dependency registration and middleware.
- **Web:** navigation, page composition, presentation state and API client usage.
- **Reusable UI:** Razor components and styling that can be hosted by Blazor WebAssembly and later Blazor Hybrid. Platform-specific capabilities must be behind abstractions/adapters.

A separate project is justified when it protects a meaningful dependency boundary or supports independent reuse. Do not create projects merely to mirror this diagram.

## 4. Frontend, UI standards and future MAUI reuse

The initial client is Blazor WebAssembly. Its HML/PRD hosting location is deferred to the shared infrastructure decision. MudBlazor is the standard UI component library for pages, layouts, navigation, forms, tables, dialogs and dashboard visualizations where its components fit.

A future MAUI client may reuse Razor components through Blazor Hybrid. This is **UI reuse across Blazor hosts**, not a claim that Razor components are native MAUI controls. Application contracts, validation rules and non-UI services should remain independent of Blazor so a future native MAUI UI remains possible.

Avoid putting business logic, persistence, device APIs or platform-specific behavior directly into Razor components.

### JavaScript prohibition

- Do not write, add, or depend on custom JavaScript for Rockpedia features.
- Prefer Blazor/.NET APIs and MudBlazor components for browser interaction and UI behavior.
- Review third-party component behavior as well as application code: a component that internally requires JavaScript interop is not automatically exempt from this policy. MudBlazor itself uses JavaScript for a limited set of capabilities and its standard installation includes a JavaScript asset; verify each selected component and avoid loading/invoking that asset unless the selected functionality requires an approved exception.
- If a required capability has no viable Blazor/.NET alternative, document the limitation, evaluate the smallest isolated exception and its maintenance/security impact, and obtain explicit owner approval before adopting it.
- Do not introduce JavaScript merely for convenience, animation, charts, DOM manipulation or a workaround for an avoidable component choice.

### Home page dashboard

The home page is a data dashboard, not a static landing/marketing page. It should present meaningful aggregate statistics about the Rockpedia encyclopedia and provide drill-down navigation from each statistic to the records behind it. Examples of candidate dimensions include counts of artists, people, albums, singles, EPs, songs and releases, and breakdowns by genre, artist or publication period. The exact metrics and filters will be defined against the finalized domain and available data.

The dashboard must be extensible: new indicators, visualizations and filter dimensions should be addable without redesigning the page shell or rewriting unrelated indicators. Users must be able to expand the dashboard's level of detail and filter the displayed indicators/results using the dimensions supported by the finalized catalog model. Filter state should be clear and consistently applied across the affected dashboard components; drill-down navigation should preserve relevant filters and selected dimensions when opening the corresponding catalog list or detail page. The initial indicator set, expansion behavior, filter dimensions, defaults and persistence of user filter preferences remain to be defined during UI/workflow design.

Dashboard queries must be served by purpose-built API read endpoints/queries and database-side aggregation. Do not load the entire catalog into the browser to calculate totals. Charts and interactions must use Blazor/.NET or approved MudBlazor capabilities and comply with the JavaScript prohibition above.

### Live dashboard updates

The Dashboard must reflect relevant committed database changes for connected clients in near real time, without manual refresh or periodic polling as the primary mechanism. This is a product requirement.

**Accepted transport: Server-Sent Events (SSE), exclusively.** The ecosystem-wide decision is recorded in [ADR-006](../decisions/ADR-006-live-ui-updates-sse.md). SignalR is rejected because the ecosystem must remain compatible with available, low-cost hosting infrastructure; it is not an approved fallback or exception.

- Keep client-to-server commands and authoritative reads on the existing HTTP API. SSE carries only small, non-sensitive invalidation events; clients refetch the affected aggregate/read model.
- Prefer the .NET System.Net.ServerSentEvents parser with HttpClient streaming in Blazor WebAssembly. No custom JavaScript is required.
- Use one stream per active browser application session, not one stream per dashboard card. Bound subscriber queues and coalesce pending invalidations.
- On initial connection and every reconnection, reload the current aggregate snapshot. The initial contract does not promise replay of every notification.
- Send heartbeat events and disable reverse-proxy buffering for SSE routes.
- Do not add or retain SignalR hubs, client packages, negotiation endpoints, backplanes or rollback paths. Migrate existing live features to SSE + HTTP and remove SignalR dependencies after replacement validation.
- For user- or administrator-specific events, authorize the stream and scope notifications to the validated principal. Anonymous access is appropriate only for public dashboard invalidations whose payload contains no catalog or user data.

**Current implementation (integrated):** PostgreSQL transactional outbox capture, per-replica LISTEN/NOTIFY, bounded SSE fan-out, outbox retention and listener health are integrated on `master`. SignalR has been removed from Rockpedia's dashboard path. See [ADR-006](../decisions/ADR-006-live-ui-updates-sse.md) for the accepted transport decision and the [project roadmap](../project-roadmap.md) / [project history](../project-history.md) for PR #137/#138 and exact-SHA validation evidence.

SSE is only the delivery transport; it does not replace durable change capture. When direct SQL writes, maintenance jobs, external database writers or multiple API replicas must be observed, use a durable transactional outbox/change log as the source of truth. PostgreSQL LISTEN/NOTIFY may wake a server-side dispatcher, but it is a hint rather than the durable event record. The dispatcher fans invalidations out to local SSE subscribers. Do not add a separate broker or microservice without measured need.

SSE uses long-lived HTTP requests and is not inherently cheaper in every topology. It is the selected ecosystem standard because it satisfies the one-way requirement with the available hosting capabilities and avoids SignalR-specific infrastructure and operational dependencies. Provider-specific request-lifetime/proxy checks are deferred until a concrete deployment is selected; they are not current architecture gates.
## 5. Backend and persistence

- PostgreSQL is the application database.
- EF Core owns relational persistence and migrations.
- The API is the only runtime component that accesses the server database directly.
- Use explicit DTOs/contracts at the HTTP boundary; do not serialize tracked EF entities directly.
- Keep migrations versioned with the persistence implementation.
- Do not apply migrations to a production database automatically until a deliberate deployment policy and rollback/recovery procedure exist.
- Each application uses its own database and database user, even when several applications share one PostgreSQL server.
- No Supabase dependency is planned for the target architecture.

## 6. Identity and authorization boundary

Auth-Gateway is a separate identity platform and deployment lifecycle.

- Auth-Gateway authenticates users, hosts the central login page, applies per-client upstream provider allowlists and provides standards-based identity tokens.
- Rockpedia integrates with Auth-Gateway through standard OIDC Authorization Code + PKCE using a Rockpedia-owned Backend-for-Frontend (BFF), which is the owner-approved and selected browser/session boundary. The BFF keeps confidential-client code redemption, token custody and session handling server-side; tokens are not exposed to Blazor WebAssembly or browser storage. The selected architecture does not mean runtime adoption is complete: package/contract integration, issuer/session validation, local identity mapping and role authorization remain tracked implementation work. See the [Auth-Gateway Integration Contract](auth-gateway-integration-contract.md). Auth-Gateway determines which sign-in providers are available for the registered Rockpedia client.
- Rockpedia does not embed the Auth-Gateway login page in an iframe or implement its own Google/GitHub authentication screen. A future AuthGateway.Blazor NuGet component may render provider buttons in Rockpedia's own Blazor page and initiate the same OIDC flow; its provider flags are presentation preferences only and cannot override Auth-Gateway client policy.
- Rockpedia maintains its own local application profile keyed by the stable external subject.
- Rockpedia owns its own roles, permissions, collection ownership and catalog authorization rules.
- Auth-Gateway does not own Rockpedia business roles or catalog permissions.
- Do not copy the existing RockLib-V1 local password/JWT implementation or add another independent login system.
- Do not duplicate upstream provider buttons, callbacks or provider credentials in Rockpedia; use the Auth-Gateway-hosted login experience through OIDC.
- OIDC/OAuth integration is a later milestone. Until then, avoid implementing production authentication or treating unauthenticated write endpoints as secure.

The consuming API must validate issuer, audience, signature, expiry and required scopes/claims. Authorization remains local to the application.

### Consumer provider preferences and local bootstrap configuration

The consumer application's configuration may declare both:
- the upstream provider instances the application wants to offer to its users; and
- the initial local administrator bootstrap identity.

Illustrative `appsettings.json`:

```json
{
  "AuthGateway": {
    "Authority": "https://auth-gateway.example.com",
    "ClientId": "rockpedia-web",
    "Providers": [
      "google",
      "github",
      "microsoft-workforce"
    ]
  },
  "Bootstrap": {
    "Enabled": true,
    "InitialAdministrator": {
      "Email": "admin@example.com"
    }
  }
}
```

The provider keys are stable instance identifiers obtained from the Auth-Gateway provider registry. The names above are examples only; an application must not assume that a provider instance exists or is enabled merely because it appears in a sample.

Provider selection is a consumer preference, not an authorization grant. The effective providers are the intersection of globally enabled/available Auth-Gateway provider instances, the server-side allowlist for the registered OIDC client, and the consumer's configured `AuthGateway:Providers` list. Auth-Gateway remains authoritative and must reject a provider that is disabled, unknown or not allowed for that client. The same configured preference can be applied by the reusable `<AuthGateway />` component or, where supported by the client integration, passed as a narrowing hint for Auth-Gateway-hosted login.

The initial administrator email is, at most, an account locator for a one-time local bootstrap; it is not a password, authentication factor, proof of authorization or permanent user key. The user must first complete normal OIDC authentication through Auth-Gateway, and the application must resolve the validated identity using the stable (iss, sub) pair. A verified email match may identify a candidate account for the bootstrap procedure, but it must never be sufficient to grant the local Admin role. Email must never replace (iss, sub) as the local identity key or be used to link accounts without a validated authentication context.

The bootstrap requires a separate protected, one-time operational authorization/proof, whose mechanism and operator procedure remain open and require owner approval. It must not be embedded in Blazor WebAssembly assets or public appsettings.json. Setting Bootstrap:Enabled must not by itself let an unauthenticated caller become an administrator. The flow must be one-time, atomic, auditable and safe under concurrent first sign-ins; after a local administrator has been securely established, restarts must not reopen bootstrap or re-grant the role. Additional local administrators are managed through the application's own authorization UI/use cases. See [Rockpedia Local-User Lifecycle](local-user-lifecycle.md).

Because Rockpedia's initial frontend is Blazor WebAssembly, its shipped `appsettings.json` is public configuration. The Auth-Gateway authority, client ID, provider keys and bootstrap email may be visible to users and must contain no client secret, provider secret, bootstrap secret or other confidential material. Any bootstrap proof must be supplied through a separate protected operational mechanism, not embedded in static frontend assets.

## 7. Application design conventions

### Architectural style: Clean Architecture + Vertical Slices

Rockpedia combines two complementary approaches:

- **Clean Architecture governs dependency direction and protects business rules.** Domain remains independent; Application defines use cases and the ports it needs; Infrastructure implements those ports; API is the composition and transport boundary.
- **Vertical Slices govern feature organization.** Application and API code is grouped by business capability and use case, rather than placing all commands, handlers, validators or endpoints in global technical folders.
- **CQRS is lightweight and use-case oriented.** Queries and commands are distinct where their responsibilities differ, but no mediator, message bus or CQRS framework is mandatory. Explicit handler invocation is the default until a concrete need justifies more infrastructure.

These are logical boundaries, not a requirement to create a project per feature. Keep project count small and use folders/namespaces for slices. A feature may have coordinated pieces in Application, API, Infrastructure, Contracts and Web while each project retains its architectural responsibility.

### Preferred

- Vertical slices organized around business capabilities.
- Small, explicit endpoint modules grouped by feature.
- Application handlers/use cases when they make a workflow independently testable.
- Explicit result/error contracts for expected business failures.
- FluentValidation or equivalent boundary validation where it adds value.
- Constructor injection and explicit composition.
- Async APIs with cancellation-token propagation.
- Tests for domain invariants and application use cases.
- Small `Program.cs`; move service registration and endpoint mapping into focused extension modules where appropriate.

### Avoid

- A large all-in-one `Program.cs` or one giant endpoint file.
- Controllers; the accepted backend style is Minimal API.
- Generic repository/unit-of-work abstractions added without a demonstrated need.
- Mandatory MediatR/mediator dispatch or a message bus when direct handler invocation is sufficient.
- Business validation or authorization rules enforced only in endpoints or UI components.
- Reflection-based auto-registration when explicit registration is simpler and more discoverable.
- Returning EF entities directly from endpoints.
- UI components coupled to a particular host or device API.
- JavaScript as a default implementation choice.
- Catch-and-retry loops that hide root causes or rebuild repeatedly without analyzing the broader impact.
- Microservices for capabilities that belong in this modular monolith.

Patterns from RockLibV2 (handlers, decorators, result types, endpoint modules) are candidates, not mandatory infrastructure. Adopt only the smallest useful form and correct known flaws before reuse.

## 8. Runtime topology

### Local development (DEV)

- .NET Aspire is mandatory as the AppHost/orchestration entry point.
- Docker is mandatory for all application and infrastructure workloads, including the Blazor frontend, API and PostgreSQL.
- Do not use Aspire project resources that launch application processes directly on the host.
- Build, test and migration workloads must have a reproducible container-based workflow.
- Each project remains independently runnable. Integrated local development across AI-Gateway, Auth-Gateway and Rockpedia shares one PostgreSQL container with separate databases and users.
- The integrated Aspire AppHost ownership and shared resource composition will be decided across the three repositories.

### HML / PRD topology — deferred

HML and PRD topology, hosting, domains, reverse proxy, TLS, container registry, CI/CD, deployment and production data services will be designed jointly across AI-Gateway, Auth-Gateway and Rockpedia. The project does not select GitHub Pages, a VPS or a production orchestrator independently.

A future deployment diagram must be added only after those shared decisions are made. Existing VPS/GHCR/Actions examples from source repositories are research inputs, not approved Rockpedia deployment decisions.

## 9. Delivery stages

1. **Architecture foundation (current):** assess sources, define boundaries and preserve the domain model.
2. **Domain and application design:** refine entities, invariants, API contracts and vertical slices.
3. **Solution scaffold:** create the .NET 11 solution and projects, package centralization, analyzers and tests.
4. **First vertical slice:** implement a narrow end-to-end catalog use case.
5. **Frontend integration:** establish reusable UI and API client boundaries.
6. **Auth-Gateway integration:** only after the separate Auth-Gateway project has a validated OIDC contract.
7. **Deployment foundation:** adapt the AI-Gateway Docker/GHCR/VPS pattern.
8. **Production validation:** secrets, real external services, HTTPS, migrations, backups/restore, observability and rollback.

## 10. Validation policy

Local structural/build validation should be performed as soon as the implementation exists. Checks requiring external credentials, provider accounts, a provisioned VPS, production secrets or real production services belong to a clearly identified final validation stage.

A green build is not evidence that authentication, production deployment, backup recovery or external integrations work. Report each validation category separately.
