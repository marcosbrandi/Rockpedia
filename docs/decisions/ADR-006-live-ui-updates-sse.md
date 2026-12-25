# ADR-006: Live UI updates with Server-Sent Events

- Status: Proposed — browser reconnection prototype validated; multi-instance and operational gates remain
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
- The Blazor WebAssembly client consumes the stream using HttpClient and SseParser, with exponential reconnect, snapshot refresh after reconnect, and a connection-scoped 45-second inactivity cancellation deadline that cancels a stalled read before retry.
- Nginx disables buffering for /api/events/.
- The existing SignalR hub remains registered and receives the same invalidation during the prototype so the two transports can be compared and rollback remains straightforward.

The initial prototype was **single API process only**. The scale-out prototype below adds durable event capture and per-replica fan-out; production deployment remains unvalidated. Exact-head CI now validates the browser's Live indicator, detection of a stalled stream when the API is paused, and recovery when the API resumes. This does not validate multi-instance delivery, long-duration resource behavior or production readiness. Do not scale the API horizontally or treat this transport as production-ready until the event source is shared across instances and restart/reconnect recovery is validated.

## Event source and future scale-out

SSE is only the delivery transport. It does not replace durable change capture.

When the application must observe direct SQL writes, maintenance jobs, external database writers, or multiple API replicas, use a durable transactional outbox/change log as the source of truth. The current candidate design for validation is:

1. Use PostgreSQL statement-level `AFTER INSERT OR UPDATE OR DELETE` triggers on the tables that actually contribute to dashboard aggregates. Each trigger inserts a compact outbox record and issues `pg_notify` on a dedicated channel in the same transaction. A rollback therefore removes both the outbox record and its notification. Statement-level triggers avoid one event per row for bulk DML.
2. Every API replica owns a dedicated PostgreSQL `LISTEN` connection. PostgreSQL delivers each committed notification to all connected listeners; each replica then fans an invalidation out to its own local SSE subscribers. No separate broker is required for this topology.
3. Treat `NOTIFY` only as a wake-up hint. Keep a durable outbox record and monotonic watermark. On listener reconnection, establish the subscription first and then read the watermark, so changes committed during listener downtime or the LISTEN startup race are detected. If the watermark advanced, publish one coalesced invalidation; the browser refetches the authoritative snapshot.
4. Retain/clean outbox rows without erasing the durable watermark needed to detect missed changes. Keep per-subscriber queues bounded and coalesce bursts.

The prototype now implements transactional outbox capture and per-replica PostgreSQL LISTEN/NOTIFY. It uses one outbox record per transaction, with a notification on the first relevant statement. On listener startup or reconnect it unconditionally invalidates the local snapshot after LISTEN is active, rather than relying on a sequence watermark (sequence allocation is not commit order). The browser refetches the authoritative snapshot. The outbox is not yet a replay API; retention and operational monitoring remain open. The implementation does not establish production readiness or change the ADR status.

Exact-head CI [run #51797100958](https://github.com/marcosbrandi/Rockpedia/actions/runs/51797100958) passed .NET build, solution tests and Docker/browser smoke tests. PostgreSQL integration coverage exercises two independent listeners, rollback, transaction coalescing and listener restart after a missed change. This is not a full multi-host deployment or a long-duration soak test. No separate broker or microservice is justified without measurement.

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
- Exact-head CI now validates browser rendering and reconnect after a controlled API interruption: the test pauses the API container (stopping heartbeat delivery while the browser and Web/Nginx container remain active), verifies the Live indicator disappears, resumes the API and verifies Live returns. Current exact-head evidence: [run #51792761003](https://github.com/marcosbrandi/Rockpedia/actions/runs/51792761003), commit `c6c6ba37deeb69deac3beb9026a106b3dff764ff`.
- Long-duration soak/resource behavior, full lifecycle/navigation/disposal races, durable outbox capture, listener/process restart recovery and multi-instance delivery remain required gates before SignalR is removed or the decision is marked Accepted.

## Ecosystem adoption

The same UI behavior is an owner-confirmed ecosystem requirement, but each repository owns its architecture and release decisions. After this Rockpedia prototype is validated, record a project-owned adoption decision in Auth-Gateway, AI-Gateway, MusicHub and Sentinel, adapting the transport to each application's hosting model and event authorization needs. Do not impose this technical decision through Repo-Governance, which remains process-only.

## Consequences

- One-way live UI updates use standard HTTP streaming and avoid SignalR's bidirectional protocol surface where it is unnecessary.
- Blazor WebAssembly can consume the stream with .NET APIs and retain the no-custom-JavaScript rule.
- SSE still holds long-lived HTTP connections. It is not inherently cheaper than SignalR; connection count, request lifetime, instance billing, database refresh volume and proxy behavior must be measured on the chosen hosting topology.
- The scale-out prototype adds outbox capture and per-replica LISTEN/NOTIFY. Production topology, retention, observability and long-duration behavior remain validation gates.


## Two-replica container smoke validation

[CI run #51799113183](https://github.com/marcosbrandi/Rockpedia/actions/runs/51799113183), exact head `816f0efd97d29a32af29b61e8998c273ce3c851c`, passed all jobs. Two API containers connected to one PostgreSQL instance received a new SSE invalidation after a PostgreSQL NOTIFY. The smoke test uses a direct notification because its database is not migrated; transactional trigger/outbox behavior is covered separately by PostgreSQL integration tests. This does not establish long-duration resource behavior or production readiness.


## Concurrent connection and resource validation

Exact-head CI [run #51802840176](https://github.com/marcosbrandi/Rockpedia/actions/runs/51802840176), commit `09d997e11195cdd5cad332538a2d3372630b69ec`, passed all three jobs: .NET build, all 299 solution tests, and Docker/browser smoke. The Docker job held 128 simultaneous HTTP SSE clients for 60 seconds, split evenly across two API replicas. All 128 received connection events and heartbeats throughout the sample. Twelve Docker resource samples showed API replica 1 at 63.52–69.76 MiB and a peak sampled CPU of 1.89%; replica 2 at 63.05–71.11 MiB and a peak sampled CPU of 0.50%. The Docker host reported 15.61 GiB available to the runner.

This establishes a low-resource functional baseline for 128 concurrent streams in the GitHub-hosted test environment. It is not a benchmark on Contabo, SmarterASP, or any production host; it does not establish long-duration soak behavior, resource ceilings, provider-specific request lifetime, or production readiness. The load and resource sample is now part of the CI workflow. Retention, monitoring, lifecycle races and production topology remain open. ADR-006 remains Proposed; SignalR remains available and no other repository has adopted this implementation.


## Prototype integration and post-merge validation

PR [#134](https://github.com/marcosbrandi/Rockpedia/pull/134) was merged by squash into `master` as `b89cc2a5ff048cd8147f91a303212bd1197f61c4` after the 128-client resource baseline and exact-head validation were successful. Post-merge [CI run #51804812850](https://github.com/marcosbrandi/Rockpedia/actions/runs/51804812850) passed all three jobs on the exact merge SHA. Automated branch cleanup [run #51805401888](https://github.com/marcosbrandi/Rockpedia/actions/runs/51805401888) succeeded and deleted the merged source branch after verifying the exact merge SHA and source-head relationship.

This integrates the Rockpedia prototype only. ADR-006 remains Proposed; SignalR remains registered as a rollback path. Production deployment, SignalR removal, other-repository adoption and a production-ready claim remain unauthorized. Long-duration soak, provider-specific request lifetime, outbox retention/cleanup, monitoring, lifecycle races and production topology remain open.


## Outbox retention and listener operations — exact-head CI validated; PR open

The operational follow-up is implemented on branch `feat/dashboard-outbox-operations`. Exact-head CI passed on commit `5ce187a29d24813ac8636c7794aca682fc9ab884`: [run #51853347781](https://github.com/marcosbrandi/Rockpedia/actions/runs/51853347781) completed successfully across .NET tests, .NET build and Docker/browser smoke. All Docker smoke steps succeeded, including direct SSE handshake, Nginx-proxied flush, two-replica invalidation, concurrent connection/resource sampling, browser reconnection and cleanup. PR #138 remains Draft and unmerged; CI success is not merge authorization.

- A hosted maintenance worker retains dashboard outbox rows for 30 days by default. It deletes in batches of 1,000 rows, at most 10 batches per cycle, every six hours. The retention window, interval, batch size and maximum batches are configurable under `DashboardEvents:OutboxRetentionDays`, `OutboxCleanupIntervalMinutes`, `OutboxCleanupBatchSize` and `OutboxCleanupMaxBatchesPerRun`. Cleanup can be disabled with `DashboardEvents:OutboxCleanupEnabled=false`.
- Deletes use the existing `occurred_at_utc` index, an ordered bounded selection and `FOR UPDATE SKIP LOCKED`; cleanup does not take a table-wide lock or delete recent rows. The default run is capped at 10,000 rows to bound database work. Transient failures retry after one minute rather than waiting for the normal six-hour interval, covering database startup/recovery.
- Each API replica tracks its own LISTEN connection state, last successful connection, last notification, last failure timestamp, consecutive failure count and exception type. Error messages and connection details are never returned by the health endpoint.
- `GET /health/dashboard-events` returns 200 when the listener is connected, 503 when it is enabled but disconnected, and 200 with status `Disabled` when deliberately disabled or when the catalog database is not configured. Existing process liveness and database readiness semantics are unchanged.
- The real-PostgreSQL integration test exercises expired-row deletion while preserving a recent outbox row. Health-state tests cover connection, notification, failure and disabled states.
- This is operational visibility and bounded retention, not an external alerting system. The health route must be polled/consumed by the eventual host monitor; no production monitoring integration or provider deployment is implied.
- The owner decided that Contabo VPS and SmarterASP host/proxy validation are out of scope for this phase; they are deferred until a concrete deployment/provider is selected and are not blockers to the current architecture evaluation. Use GitHub-hosted CI evidence plus documented provider capabilities/limits for the current hosting comparison. External monitoring integration and broader lifecycle race coverage remain production-readiness follow-ups. The hosting decision for this phase can proceed without deploying to either provider. ADR-006 remains Proposed; SignalR remains available as rollback.
