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

The GitHub Actions workflow `.github/workflows/validate-dev-scaffold.yml` restores and builds the API, Web and AppHost projects, then builds both Docker images. It does not start the containers or validate runtime networking, database provisioning, browser behavior or persistence. Those checks remain in the final local validation stage.

## Resource model

| Resource | Responsibility |
|---|---|
| `postgres` | Local PostgreSQL server; data persisted in a Docker volume |
| `rockpedia-api` | ASP.NET Core API, connected to the `rockpedia` database resource; Data Protection key ring persisted in a dedicated Docker volume |
| `rockpedia-web` | Static Blazor WebAssembly hosting and same-origin API reverse proxy |

The current AppHost is intentionally standalone. The exact shared PostgreSQL composition and per-application database-user provisioning must be reconciled with the integrated AppHost design before claiming full compliance with the shared-database ADR. The current scaffold must not be used as evidence that least-privilege database users have already been provisioned.


### Cursor-protection key storage

The API protects community pagination cursors with ASP.NET Core Data Protection. In local Aspire development, the AppHost mounts the named Docker volume `rockpedia-api-data-protection-keys` at `/var/lib/rockpedia/data-protection-keys` and sets `DataProtection:KeysPath` to that path. This keeps issued cursors valid when the API container is replaced or restarted. Do not delete this volume during routine development cleanup if retaining cursor continuity matters.

Outside Development, `DataProtection:KeysPath` is mandatory. HML/PRD must provide durable storage shared by all API replicas, restrict access to the key directory, and define backup/recovery and key-at-rest protection. The deployment topology and secret/key management remain part of the deferred shared hosting design; this local Docker volume is not a production storage recommendation.

## Health checks and verification

The API exposes:

- `GET /health/live`: process liveness.
- `GET /health/ready`: database connectivity readiness.

The Web container exposes `/health/live` through Nginx.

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
