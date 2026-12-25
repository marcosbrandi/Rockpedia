# ADR-006: Live UI updates with Server-Sent Events

- Status: Proposed — implementation prototype in progress
- Date: 2026-12-25
- Scope: Rockpedia dashboard; candidate reference pattern for the Rockpedia ecosystem

## Context

The ecosystem's Blazor/MudBlazor applications share a common UI direction: an expandable, filterable dashboard with server-derived aggregates, consistent application navigation, and automatic updates when relevant committed data changes. The UI must not require manual page refresh or frequent polling as its primary live-update mechanism.

Rockpedia's dashboard currently uses SignalR. Its live requirement is one-way: the server announces that data changed, and the browser refetches the current aggregate through the existing HTTP API. The dashboard does not send commands through the live connection. The project also avoids custom JavaScript and uses Blazor WebAssembly.

AI-Gateway already uses SSE for token streaming in its Playground. That is useful implementation experience, but token streaming and domain-change invalidation are distinct event workloads and must not be conflated.

## Proposed decision

Use **Server-Sent Events (SSE) as the default transport for server-to-browser invalidation notifications** when a UI feature needs one-way live updates.

1. Keep commands and authoritative reads on the existing HTTP API. SSE is not an API replacement and must not carry complete catalog records or dashboard snapshots.
2. Publish small, non-sensitive invalidation events after successful commits. A client refetches only the affected aggregate/read model through its existing API client.
3. Use one SSE connection per active browser application session, shared by the relevant UI components. Do not open a separate stream for each card or widget.
4. Prefer the .NET System.Net.ServerSentEvents parser with HttpClient streaming in Blazor WebAssembly. Do not introduce custom JavaScript or browser EventSource interop for convenience.
5. On connection and every reconnection, refetch the current snapshot. The initial contract does not promise replay of every notification; invalidations may be coalesced because the database/API remains authoritative.
6. Bound each subscriber queue and coalesce pending invalidations. A slow client must not cause unbounded server memory growth.
7. Send periodic heartbeat events and configure every reverse proxy to disable response buffering for SSE routes.
8. Keep SignalR for a concrete requirement that needs client-to-server messaging, groups/method invocation, or another capability SSE does not provide. Do not retain SignalR merely because it is already familiar.
9. Treat event authorization independently from page/API authorization. Public anonymous streams are acceptable only for public aggregate invalidations; user- or administrator-specific events must be authenticated and scoped to the correct principal.

## Prototype boundary

This branch implements a Rockpedia-only prototype:

- GET /api/events/dashboard streams timestamp-only invalidations.
- The API fans out through bounded in-process subscriber channels and emits heartbeat events.
- The Blazor WebAssembly client consumes the stream using HttpClient and SseParser, with exponential reconnect and snapshot refresh after reconnect.
- Nginx disables buffering for /api/events/.
- The existing SignalR hub remains registered and receives the same invalidation during the prototype so the two transports can be compared and rollback remains straightforward.

The prototype is **single API process only**. It does not yet provide durable event replay or cross-instance fan-out. Do not scale the API horizontally or treat this transport as production-ready until the event source is shared across instances and reconnect recovery is validated.

## Event source and future scale-out

SSE is only the delivery transport. It does not replace durable change capture.

When the application must observe direct SQL writes, maintenance jobs, external database writers, or multiple API replicas, use a durable transactional outbox/change log as the source of truth. PostgreSQL LISTEN/NOTIFY may wake a server-side dispatcher, but notifications are hints and must not be the only event record. The dispatcher then fans invalidations out to local SSE subscribers. Do not introduce a separate broker or microservice without measured need.

## Acceptance criteria

- The API returns text/event-stream and immediately emits a connection event; domain invalidations are sent only after a write notification is raised.
- Multiple connected clients receive the same invalidation.
- A slow subscriber has a bounded queue and receives the newest pending invalidation rather than an unbounded backlog.
- Disconnect cancels the subscription and releases its channel.
- Heartbeats keep an otherwise idle stream active.
- Blazor reconnects with bounded backoff and refreshes the snapshot after every connection.
- The existing dashboard remains usable if the stream is unavailable; live updates are best-effort and never block or fail catalog writes.
- Nginx does not buffer SSE responses.
- No custom JavaScript is introduced.
- Exact-head CI validates .NET build, all tests, both container images, direct API SSE response headers/handshake, and prompt delivery of the initial `connected` event through Nginx with buffering disabled.
- Browser rendering, long-duration connections, reconnect after a real network interruption, and multi-instance delivery remain separate required gates before SignalR is removed or the decision is marked Accepted.

## Ecosystem adoption

The same UI behavior is an owner-confirmed ecosystem requirement, but each repository owns its architecture and release decisions. After this Rockpedia prototype is validated, record a project-owned adoption decision in Auth-Gateway, AI-Gateway, MusicHub and Sentinel, adapting the transport to each application's hosting model and event authorization needs. Do not impose this technical decision through Repo-Governance, which remains process-only.

## Consequences

- One-way live UI updates use standard HTTP streaming and avoid SignalR's bidirectional protocol surface where it is unnecessary.
- Blazor WebAssembly can consume the stream with .NET APIs and retain the no-custom-JavaScript rule.
- SSE still holds long-lived HTTP connections. It is not inherently cheaper than SignalR; connection count, request lifetime, instance billing, database refresh volume and proxy behavior must be measured on the chosen hosting topology.
- The initial in-process implementation is intentionally limited to one API process. Durable outbox/replay and shared fan-out remain production scale-out gates.
