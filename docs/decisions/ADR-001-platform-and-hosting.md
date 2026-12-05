# ADR-001: Platform and environment direction

- Status: Accepted for platform and DEV; HML/PRD hosting deferred
- Date: 2026-12-04

## Context

The source repositories contain different generations of .NET, hosting and persistence decisions. Rockpedia needs a coherent platform and local development baseline that supports Blazor WebAssembly, a separately containerized API, PostgreSQL and a future mobile client.

The user is converging AI-Gateway, Auth-Gateway and Rockpedia on shared infrastructure. HML and PRD topology, hosting, domains, container registry, CI/CD and deployment orchestration must therefore be decided jointly across all three projects, not independently by Rockpedia.

## Accepted platform decisions

- .NET 11 / C# 15.
- ASP.NET Core Minimal API.
- PostgreSQL with EF Core.
- Modular monolith organized by vertical slices.
- Blazor WebAssembly frontend; hosting location remains undecided for HML/PRD.
- ASP.NET Core API and frontend workloads execute in Docker during DEV.
- .NET Aspire is mandatory for DEV orchestration; all application and infrastructure workloads run in Docker containers.
- Integrated DEV uses one shared PostgreSQL container with separate databases and users for AI-Gateway, Auth-Gateway and Rockpedia.
- A separate database and database user are maintained for each application.

## Deferred environment decisions

- HML and PRD hosting provider and topology.
- Frontend hosting and API/BFF placement.
- Domains, DNS, reverse proxy and public TLS.
- Container registry and image-publishing policy.
- CI/CD and deployment orchestration.
- Production database placement, backup and recovery architecture.

These decisions will be designed together across AI-Gateway, Auth-Gateway and Rockpedia. No VPS, GitHub Pages or production Docker Compose topology is selected by this ADR.

## Consequences

- Aspire is the required entry point for DEV.
- Application services and databases must run in Docker; host-process application resources do not satisfy the DEV policy.
- The integrated Aspire AppHost ownership and shared resource composition are cross-repository decisions.
- Frontend/API routing, CORS, secrets and version compatibility will be specified after the shared HML/PRD topology is selected.
- Supabase is not part of the target architecture.

## Alternatives considered

- Supabase as the target database/auth/storage platform: rejected.
- Selecting GitHub Pages plus VPS as the HML/PRD topology inside Rockpedia: deferred to the shared infrastructure decision.
- Microservices: rejected; current scope is a modular monolith.
