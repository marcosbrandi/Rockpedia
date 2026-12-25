# Local development with Docker and .NET Aspire

## Status and scope

This is the supported development entry point for Rockpedia.

- Runtime: .NET 11.
- Orchestration: .NET Aspire 17.
- Application and infrastructure workloads: Docker containers.
- Frontend: Blazor WebAssembly, served by an Nginx container.
- Backend: ASP.NET Core API container.
- Database: PostgreSQL container with a persistent Docker volume.
- HML and PRD topology: intentionally out of scope; these decisions are shared across the related projects.

The AppHost is an initial development scaffold. Its first successful local run, container health and end-to-end browser/API/database checks are still pending. Do not interpret this document as evidence that those checks have passed.

## Repository layout

- `src/Rockpedia.AppHost`: Aspire orchestration.
- `src/Rockpedia.Api`: API and API Dockerfile.
- `src/Rockpedia.Web`: Blazor WebAssembly project, Nginx configuration and Dockerfile.
- `src/Rockpedia.Shared.Models`: shared models.
- `src/Rockpedia.Shared.UI`: reusable Razor UI.

## Prerequisites

Install and start Docker Desktop or Docker Engine. The .NET SDK is selected by the repository-root `global.json`. The Aspire CLI is pinned in `.config/dotnet-tools.json`.

No host-installed PostgreSQL server is required. Do not start the legacy Docker Compose or Supabase stack for this workflow.

## Start the development environment

Run from the repository root in PowerShell:

```powershell
dotnet --version
docker version
dotnet tool restore
dotnet tool run aspire -- run --apphost .\src\Rockpedia.AppHost\Rockpedia.AppHost.csproj
```

Aspire starts the AppHost and its Docker resources and displays the dashboard URL and application endpoints. The web container serves the Blazor WebAssembly files. Browser API requests use the same origin under `/api`; Nginx forwards them to the API container.

## Automated validation

The GitHub Actions workflow `.github/workflows/validate-dev-scaffold.yml` restores and builds the API, Web and AppHost projects, builds both Docker images, starts temporary PostgreSQL/API/Web containers, and verifies that the initial SSE `connected` event reaches the client through the Nginx reverse proxy with buffering disabled. This is a focused container/proxy smoke test; it does not validate browser rendering, database migrations or application data flows, persistent-volume recovery, long-duration connection behavior, or reconnect under real network interruption. Those checks remain in the final runtime/browser validation stage.

## Resource model

| Resource | Responsibility |
|---|---|
| `postgres` | Local PostgreSQL server; data persisted in a Docker volume |
| `rockpedia-api` | ASP.NET Core API, connected to the `rockpedia` database resource |
| `rockpedia-web` | Static Blazor WebAssembly hosting and same-origin API reverse proxy |

The current AppHost is intentionally standalone. The exact shared PostgreSQL composition and per-application database-user provisioning must be reconciled with the integrated AppHost design before claiming full compliance with the shared-database ADR. The current scaffold must not be used as evidence that least-privilege database users have already been provisioned.

## Health checks and verification

The API exposes:

- `GET /health/live`: process liveness.
- `GET /health/ready`: database connectivity readiness.
- `GET /health/dashboard-events`: per-replica PostgreSQL LISTEN status; returns 200 when connected, 503 when enabled but disconnected, or 200/Disabled when intentionally disabled or when the catalog database is not configured.

The Web container exposes `/health/live` through Nginx.

Dashboard event operations are configurable through environment variables (the standard .NET configuration mapping uses double underscores):

| Setting | Default | Purpose |
|---|---:|---|
| `DashboardEvents__PostgresListenerEnabled` | `true` | Enable PostgreSQL LISTEN/NOTIFY per API replica. |
| `DashboardEvents__OutboxCleanupEnabled` | `true` | Enable bounded outbox retention cleanup. |
| `DashboardEvents__OutboxRetentionDays` | `30` | Retain outbox rows for this many days. |
| `DashboardEvents__OutboxCleanupIntervalMinutes` | `360` | Cleanup interval (six hours). |
| `DashboardEvents__OutboxCleanupBatchSize` | `1000` | Maximum rows selected per batch. |
| `DashboardEvents__OutboxCleanupMaxBatchesPerRun` | `10` | Maximum batches per cycle (10,000 rows by default). |

Cleanup uses the existing timestamp index and PostgreSQL `SKIP LOCKED` semantics. It does not apply migrations; the dashboard outbox migration must already be present. The listener health endpoint is per replica and should be included in the eventual host monitoring checks.

During the final local validation stage, verify all of the following:

1. Aspire dashboard reports PostgreSQL, API and Web containers running.
2. API `/health/live` returns HTTP 200.
3. API `/health/ready` returns HTTP 200 only after PostgreSQL is reachable.
4. Web `/health/live` returns HTTP 200.
5. The browser loads the Blazor WebAssembly application.
6. Browser requests to `/api/*` reach the API through the same origin.
7. API data access works against the Rockpedia database.
8. Development-only mutations work in the local environment. Outside Development, unauthenticated write operations and personal-data endpoints return 404 until the Auth-Gateway integration and local authorization are implemented.
9. Stopping and restarting the AppHost preserves the local PostgreSQL volume.

No database migration is automatically applied by the AppHost. Schema and migration execution remain a separately controlled development task. Never point this development environment at a production database.

## Stop the environment

Stop the foreground Aspire process with `Ctrl+C`. Aspire stops the application resources; the PostgreSQL data volume remains available for the next run.

Do not use `docker compose down -v` as a routine stop command: deleting volumes destroys local database data.

## Troubleshooting notes

- If Docker is unavailable, start Docker Desktop/Engine and retry.
- If the Aspire CLI is missing, run `dotnet tool restore` from the repository root.
- If a Docker build fails, inspect the Docker build output and the project-reference paths in the Dockerfile. Both application Dockerfiles use the repository root as build context.
- If the API readiness endpoint returns HTTP 503, inspect PostgreSQL and the API's `ConnectionStrings:DefaultConnection` environment configuration.
- Do not reintroduce host-process Aspire project resources; application workloads must remain containerized.

## Legacy setup documentation

[`SETUP_DOCKER.md`](../../SETUP_DOCKER.md) is retained as a historical pointer only. Its former Visual Studio, .NET 10, Supabase and Docker Compose instructions are not the current development workflow.
