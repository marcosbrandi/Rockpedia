# Rockpedia

Rockpedia is a rock-music knowledge and release catalog. This repository is undergoing a deliberate architectural redesign; legacy implementation material is retained only as reference and must not be mistaken for the current target.

## Current architecture

The accepted target is documented in [Target architecture](docs/architecture/target-architecture.md).

- .NET 11 / C# 15.
- ASP.NET Core Minimal API.
- PostgreSQL with Entity Framework Core.
- Blazor WebAssembly.
- MudBlazor as the UI component standard.
- Clean Architecture dependency boundaries and vertical slices.
- Auth-Gateway as the external identity platform.
- No custom JavaScript by default.
- Docker + .NET Aspire for all local development workloads.

HML and PRD hosting, domains, reverse proxy, TLS, registry, CI/CD and deployment topology are intentionally deferred to the shared architecture across the related projects.

## Local development

See [Docker + Aspire development guide](docs/development/docker-aspire.md).

The Aspire AppHost and Dockerfiles are an initial development scaffold. GitHub Actions successfully restored and built the API, Web and AppHost projects and built both Docker images on 2026-12-05 ([run](https://github.com/marcosbrandi/RockPedia/actions/runs/47537956756)). Container startup, browser/API routing, PostgreSQL readiness and persistence still require the final local validation described in the development guide.

## Repository structure

- `src/Rockpedia.AppHost`: local Aspire orchestration.
- `src/Rockpedia.Api`: ASP.NET Core API and persistence.
- `src/Rockpedia.Web`: Blazor WebAssembly client.
- `src/Rockpedia.Shared.Models`: shared model types.
- `src/Rockpedia.Shared.UI`: reusable Razor components.
- `docs/architecture`: target architecture, domain model and contracts.
- `docs/decisions`: accepted and proposed architecture decisions.
- `docs/development`: development workflows.

## Important boundaries

- Rockpedia owns its catalog, local application profile, roles, permissions and user data.
- Auth-Gateway owns central authentication and OIDC identity.
- Rockpedia must not implement a parallel local password/login system.
- Each application owns its database, schema and migrations, even when development infrastructure shares one PostgreSQL server.
- Do not apply migrations to production automatically.
- Do not infer production hosting decisions from local Docker/Aspire configuration.

## Legacy material

Older setup guides and code may refer to .NET 10, Supabase, GitHub Pages, Visual Studio startup profiles or Docker Compose. Those are historical artifacts, not the accepted target. Use the architecture and development documents linked above.


## Persistent project memory

The repository-wide working memory is [`PROJECT_MEMORY.md`](PROJECT_MEMORY.md). It records the state of all relevant branches, exact heads, open PRs, verified CI evidence, unresolved product/architecture decisions and next gates. It must be updated from whichever branch is under development, not only from the default branch. The mandatory preflight, synchronization and closeout rules are in [`AGENTS.md`](AGENTS.md).
