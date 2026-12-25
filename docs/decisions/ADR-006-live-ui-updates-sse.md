# ADR-006: Live UI updates with Server-Sent Events

- Status: **Accepted — architecture decision (2026-12-25); production-readiness assessment remains separate**
- Decision owner: Project owner
- Scope: Rockpedia implementation and the default live-update architecture for active Rockpedia ecosystem repositories

## Context

The active ecosystem projects share a Blazor/MudBlazor UI direction, including expandable dashboards with server-derived aggregates and automatic refresh when relevant committed data changes. The live-update requirement for these dashboards is primarily unidirectional: the server informs the browser that data changed, and the browser reloads the authoritative view through HTTP.

The ecosystem must remain deployable on infrastructure with limited availability of specialized hosting features and must minimize operational complexity and cost. The current Rockpedia dashboard had a SignalR implementation, but its bidirectional transport is unnecessary for this requirement and its infrastructure/hosting implications are not an acceptable default for the ecosystem.

Rockpedia's SSE implementation has demonstrated browser reconnection, Nginx response flushing, multi-replica notification fan-out, bounded subscriber behavior, and sustained concurrent connections in repeatable GitHub-hosted CI. These results support the architectural choice; they are not a production-provider benchmark.

## Accepted decision

**Server-Sent Events (SSE) is the exclusive approved transport for server-to-browser live updates across the active Rockpedia ecosystem. SignalR is rejected and must be retired.**

1. Use SSE for unidirectional server-to-browser updates, including dashboard invalidation, status changes and notifications.
2. Use the existing HTTP APIs for client-to-server commands and authoritative reads. SSE is not an API replacement and must not carry complete catalog records or dashboard snapshots.
3. Publish small, non-sensitive invalidation events only after successful commits. The browser refetches the affected aggregate/read model through HTTP.
4. Share one SSE connection per active browser application session across relevant UI components. Do not open a separate stream for each card or widget.
5. In Blazor WebAssembly, prefer the .NET `System.Net.ServerSentEvents` parser with `HttpClient` streaming. Do not introduce custom JavaScript or browser `EventSource` interop.
6. On initial connection and every reconnection, refetch the current authoritative snapshot. The initial contract does not promise replay of every notification; invalidations may be coalesced.
7. Bound each subscriber queue and coalesce pending invalidations. Slow clients must not cause unbounded server memory growth.
8. Send periodic heartbeat events and configure reverse proxies to disable response buffering for SSE routes.
9. Authorize each stream independently from page/API authorization. Anonymous streams are acceptable only for public invalidations; user- or administrator-specific events must be authenticated and scoped to the validated principal.
10. **Do not add, retain, or recommend SignalR** as a primary transport, fallback, rollback path, optional adapter or future default. Do not introduce SignalR hubs, client packages, negotiation endpoints or backplanes. Existing SignalR functionality must be migrated to the SSE + HTTP model and its SignalR dependencies removed after the replacement is validated.
11. If a future feature appears to require bidirectional interaction, keep commands on HTTP and server notifications on SSE. Any genuinely different transport proposal requires a new explicit owner decision; SignalR is not an implicit exception.

This is an ecosystem-wide architectural decision, not a Repo-Governance rule. Each project owns its project-specific ADR, migration plan, implementation, validation and release. Repo-Governance remains process-only.

## Rockpedia implementation

The Rockpedia implementation uses:

- `GET /api/events/dashboard` as the SSE stream for timestamp-only invalidations.
- A bounded in-process subscriber registry with coalescing and heartbeat events.
- PostgreSQL transactional outbox capture and per-replica `LISTEN/NOTIFY` to fan committed changes to every API replica. `NOTIFY` is a wake-up hint; the outbox remains the durable change record.
- Listener startup/reconnect invalidation after the PostgreSQL subscription is active, so changes missed during downtime are recovered by refetching the authoritative snapshot.
- Bounded outbox retention/cleanup and per-replica listener health reporting through `GET /health/dashboard-events`.
- Nginx response buffering disabled for the SSE route.
- A Blazor WebAssembly client using .NET streaming APIs, bounded reconnect backoff and a connection-scoped inactivity deadline.

The existing SignalR hub, API registration, Web client package and SignalR-specific test were removed from `master` by PR [#138](https://github.com/marcosbrandi/Rockpedia/pull/138), merge commit `1b6842dbc6c4f88f820c561649dc6277f981f7f6`. Exact-SHA post-merge CI [#51857747331](https://github.com/marcosbrandi/Rockpedia/actions/runs/51857747331) passed all three jobs, and automated cleanup [#51858424344](https://github.com/marcosbrandi/Rockpedia/actions/runs/51858424344) succeeded; the source branch was confirmed absent.

## Validation evidence

- The Rockpedia prototype was integrated by PR [#134](https://github.com/marcosbrandi/Rockpedia/pull/134), merge commit `b89cc2a5ff048cd8147f91a303212bd1197f61c4`. Post-merge CI [#51804812850](https://github.com/marcosbrandi/Rockpedia/actions/runs/51804812850) passed all required jobs, and automated branch cleanup succeeded in [#51805401888](https://github.com/marcosbrandi/Rockpedia/actions/runs/51805401888).
- Two-replica container smoke validation passed in [#51853347781](https://github.com/marcosbrandi/Rockpedia/actions/runs/51853347781), including direct SSE handshake, Nginx-proxied flush, cross-replica invalidation, concurrent connections and browser reconnection.
- The 30-minute soak in [#51839572772](https://github.com/marcosbrandi/Rockpedia/actions/runs/51839572772) held 128 SSE streams across two API replicas, delivered all 30 notification rounds to every client, delivered heartbeats, reported no stream errors and cleaned up successfully. The measured resource samples are GitHub-runner observations, not production sizing guarantees.
- The outbox retention and listener-health implementation passed .NET tests, build and Docker/browser smoke in [#51853347781](https://github.com/marcosbrandi/Rockpedia/actions/runs/51853347781) on implementation commit `5ce187a29d24813ac8636c7794aca682fc9ab884`.
- PR [#138](https://github.com/marcosbrandi/Rockpedia/pull/138) integrated the outbox/listener operations and SignalR retirement as `1b6842dbc6c4f88f820c561649dc6277f981f7f6`. Exact-SHA post-merge CI [#51857747331](https://github.com/marcosbrandi/Rockpedia/actions/runs/51857747331) passed .NET build, solution tests and Docker/browser smoke; automated cleanup [#51858424344](https://github.com/marcosbrandi/Rockpedia/actions/runs/51858424344) succeeded and deleted the source branch.
- PR [#137](https://github.com/marcosbrandi/Rockpedia/pull/137) integrated the 30-minute soak workflow as `588dbf382841e3e9fdaae6f9aaf1c3dd8daf8ddd`. Exact-SHA post-merge CI [#51857809620](https://github.com/marcosbrandi/Rockpedia/actions/runs/51857809620) passed all three jobs; automated cleanup [#51858442486](https://github.com/marcosbrandi/Rockpedia/actions/runs/51858442486) succeeded and deleted the source branch.

These validations establish architectural and implementation viability in CI. They do not establish production readiness or a provider-specific performance/cost guarantee.

## Ecosystem adoption and migration

The default applies to all active ecosystem projects: Rockpedia, Auth-Gateway, MusicHub, AI-Gateway and Sentinel, as well as future active components.

Each repository must:
1. Record the accepted SSE-only decision in its own architecture documentation.
2. Use SSE + HTTP for new one-way live-update features.
3. Inventory and remove existing SignalR hubs, client packages, negotiation endpoints, backplanes, tests and documentation as part of a validated migration.
4. Preserve existing product behavior while replacing the transport.
5. Validate reconnection, heartbeats, proxy flushing, bounded resource use, authorization and lifecycle/disposal behavior in its own hosting model.
6. Update its own project memory and roadmap with exact branch/SHA/PR/CI evidence.

Project-owned SSE-only ADR adoption has been merged on the default branches of Auth-Gateway (PR #79), MusicHub (PR #31), Sentinel (PR #23) and AI-Gateway (PR #115). Their ADRs do not imply new SSE endpoints where no live-update feature exists. AI-Gateway's separate documentation adoption for `integration/consolidated` remains open in PR #114; its documentation check passed, but Build fails at restore because YamlDotNet 18.1.0 triggers high-severity NU1903 (GHSA-r5w3-c3gf-w53h). Do not merge that branch until the audit blocker is resolved and exact-head Build passes.

## Consequences and operational boundaries

- SSE provides the required one-way server push without adopting SignalR's bidirectional protocol surface or specialized hosting assumptions.
- SSE still uses long-lived HTTP requests. It is not inherently cheaper in every topology; the choice is based on the ecosystem's infrastructure availability, hosting compatibility and cost constraints, together with the demonstrated CI viability.
- HTTP remains authoritative for commands and reads. A dropped or coalesced invalidation cannot corrupt data; reconnection causes a fresh snapshot read.
- Monitoring integration and broader lifecycle/navigation/disposal race coverage remain production-readiness follow-ups.
- Provider-specific request-lifetime and proxy validation is deferred until a concrete provider/deployment is selected. **No Contabo VPS or SmarterASP validation will be performed in this phase**, by explicit owner decision. This is not a blocker to the current architecture decision.
- The architecture decision is Accepted; it does not authorize production deployment or establish provider-specific performance/cost guarantees. Existing project-owned ADR adoption is integrated, but implementation remains feature-driven and each project validates its own live-update requirements.
